using ECommerce.Application.DeliveryContext;
using ECommerce.Application.Integration;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Interfaces;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Persistence;

internal static class ShopStateBuilder
{
    public static RestoredShopState Restore(ShopMemento memento, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(memento);
        ArgumentNullException.ThrowIfNull(logger);
        var payload = memento.CopyPayload();
        if (payload.Version != 1)
        {
            throw new ArgumentException($"Неподдерживаемая версия снимка: {payload.Version}.", nameof(memento));
        }

        var settings = payload.ShopSettings
            ?? throw new ArgumentException("В снимке отсутствуют настройки магазина.", nameof(memento));
        if (settings.MaxActiveOrders <= 0 || settings.WarehouseLoadLimit <= 0 ||
            settings.WarehouseCapacities is null || payload.ProductsData is null ||
            payload.WarehouseStock is null || payload.OrdersData is null ||
            payload.ActiveDiscounts is null || payload.ReservationsData is null ||
            payload.OrderAccounting is null || payload.ProductIdCounter < 0 || payload.OrderIdCounter < 0)
        {
            throw new ArgumentException("Снимок магазина содержит отсутствующие или некорректные категории.", nameof(memento));
        }

        var capacities = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (warehouseName, capacity) in settings.WarehouseCapacities)
        {
            if (string.IsNullOrWhiteSpace(warehouseName) || capacity <= 0 ||
                !capacities.TryAdd(warehouseName.Trim(), capacity))
            {
                throw new ArgumentException("Снимок содержит недопустимое или повторяющееся имя склада/вместимость.", nameof(memento));
            }
        }

        if (!capacities.TryGetValue("main", out var mainCapacity) || mainCapacity != settings.WarehouseLoadLimit)
        {
            throw new ArgumentException("Вместимость основного склада не совпадает с настройками.", nameof(memento));
        }

        var products = new Dictionary<int, Product>();
        foreach (var productData in payload.ProductsData)
        {
            var product = ProductSnapshotFactory.Restore(productData);
            if (!products.TryAdd(product.Id.Value, product))
            {
                throw new ArgumentException($"Повторяется ID товара {product.Id}.", nameof(memento));
            }
        }

        var productsByWarehouse = capacities.Keys.ToDictionary(
            name => name,
            _ => new List<Product>(),
            StringComparer.OrdinalIgnoreCase);
        var stockedProductIds = new HashSet<int>();
        foreach (var stock in payload.WarehouseStock)
        {
            if (stock is null || !productsByWarehouse.TryGetValue(stock.WarehouseId, out var warehouseProducts) ||
                !products.TryGetValue(stock.ProductId, out var product) || stock.Quantity < 0 ||
                stock.Quantity != product.Quantity.Value || !stockedProductIds.Add(stock.ProductId))
            {
                throw new ArgumentException("Складские остатки не соответствуют каталогу товаров.", nameof(memento));
            }

            warehouseProducts.Add(product);
            if (warehouseProducts.Count > capacities[stock.WarehouseId])
            {
                throw new ArgumentException($"Склад '{stock.WarehouseId}' превышает сохранённую вместимость.", nameof(memento));
            }
        }

        if (stockedProductIds.Count != products.Count)
        {
            throw new ArgumentException("Не для всех товаров снимка указано размещение на складе.", nameof(memento));
        }

        var warehouses = productsByWarehouse.ToDictionary(
            pair => pair.Key,
            pair => Warehouse.Create(pair.Value, capacities[pair.Key], logger),
            StringComparer.OrdinalIgnoreCase);

        var orders = new List<Order>(payload.OrdersData.Count);
        var orderIds = new HashSet<int>();
        foreach (var orderData in payload.OrdersData)
        {
            if (orderData is null || orderData.Id <= 0 || !orderIds.Add(orderData.Id) ||
                string.IsNullOrWhiteSpace(orderData.Customer) || string.IsNullOrWhiteSpace(orderData.Region) ||
                string.IsNullOrWhiteSpace(orderData.DeliveryType) || string.IsNullOrWhiteSpace(orderData.DeliveryRegion) ||
                !Enum.IsDefined(orderData.Status) || orderData.Items is null || orderData.Items.Count == 0 ||
                orderData.AppliedDiscounts is null)
            {
                throw new ArgumentException("Снимок содержит некорректный заказ.", nameof(memento));
            }

            var items = orderData.Items.Select(DiscountSnapshotFactory.Restore).ToList();
            var discounts = orderData.AppliedDiscounts.Select(discount =>
            {
                if (discount is null || discount.OrderId != orderData.Id)
                {
                    throw new ArgumentException("Скидка заказа имеет неверную связь с заказом.", nameof(memento));
                }

                return DiscountSnapshotFactory.Restore(discount);
            }).ToList();
            var delivery = ShopSnapshotFactory.RestoreDelivery(
                orderData.DeliveryType,
                orderData.DeliveryRegion);
            orders.Add(Order.Restore(
                OrderId.FromValue(orderData.Id),
                orderData.Customer,
                orderData.Region,
                items,
                delivery,
                orderData.Status,
                orderData.CreatedAt,
                discounts,
                logger));
        }

        ValidateActiveDiscounts(payload.ActiveDiscounts, orders);
        ValidateReservations(payload.ReservationsData, payload.OrdersData);
        var highestProductId = payload.ProductsData.Select(product => product.Id)
            .Concat(payload.OrdersData.SelectMany(order => order.Items.Select(item => item.ProductId)))
            .DefaultIfEmpty()
            .Max();
        var highestOrderId = payload.OrdersData.Select(order => order.Id).DefaultIfEmpty().Max();
        if (payload.ProductIdCounter < highestProductId || payload.OrderIdCounter < highestOrderId)
        {
            throw new ArgumentException("Счётчики ID снимка меньше используемых идентификаторов.", nameof(memento));
        }

        var orderManager = OrderManager.Create(settings.MaxActiveOrders, logger);
        orderManager.RestoreOrders(orders);
        orderManager.RestoreAccountingState(payload.OrderAccounting);
        var mediator = new ShopMediator(warehouses, orderManager, logger);
        mediator.RestoreReservations(payload.ReservationsData.Select(reservation =>
        {
            if (reservation is null)
            {
                throw new ArgumentException("Снимок содержит пустую запись резервирования.", nameof(memento));
            }

            return (reservation.OrderId, reservation.ProductId, reservation.Quantity);
        }));

        return new RestoredShopState(warehouses["main"], orderManager, mediator);
    }

    private static void ValidateActiveDiscounts(IReadOnlyCollection<DiscountData> activeDiscounts, IReadOnlyCollection<Order> orders)
    {
        var expected = orders
            .Where(order => order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped)
            .SelectMany(order => order.Discounts.Select(discount =>
                System.Text.Json.JsonSerializer.Serialize(
                    DiscountSnapshotFactory.Capture(discount, order.Id.Value, isActive: true))))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var actual = activeDiscounts
            .Select(discount =>
            {
                if (discount is null || discount.OrderId is null || !discount.IsActive)
                {
                    throw new ArgumentException("Активная скидка не связана с активным заказом.", nameof(activeDiscounts));
                }

                _ = DiscountSnapshotFactory.Restore(discount);
                return System.Text.Json.JsonSerializer.Serialize(discount);
            })
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
        {
            throw new ArgumentException("Набор активных скидок не соответствует заказам снимка.", nameof(activeDiscounts));
        }
    }

    private static void ValidateReservations(
        IReadOnlyCollection<ReservationData> reservations,
        IReadOnlyCollection<OrderData> orders)
    {
        var ordersById = orders.ToDictionary(order => order.Id);
        foreach (var reservation in reservations)
        {
            if (reservation is null || !ordersById.TryGetValue(reservation.OrderId, out var order) ||
                order.Status == OrderStatus.Cancelled ||
                !order.Items.Any(item => item.ProductId == reservation.ProductId && item.Quantity == reservation.Quantity))
            {
                throw new ArgumentException("Резервирование не соответствует строкам активного заказа.", nameof(reservations));
            }
        }
    }
}
