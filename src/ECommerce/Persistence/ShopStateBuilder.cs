using System.Text.Json;
using ECommerce.Application;
using ECommerce.Core.Interfaces;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Persistence;

/// <summary>Проверяет снимок и заранее строит новую модель магазина.</summary>
internal static class ShopStateBuilder
{
    public static RestoredShopState Restore(ShopMemento memento, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(memento);
        ArgumentNullException.ThrowIfNull(logger);

        var payload = memento.CopyPayload();
        var settings = payload.ShopSettings
            ?? throw Invalid("В снимке отсутствуют настройки магазина.");

        if (payload.Version != FileValidator.CurrentVersion ||
            settings.MaxActiveOrders <= 0 || settings.WarehouseLoadLimit <= 0 ||
            settings.WarehouseCapacities is null || payload.ProductsData is null ||
            payload.WarehouseStock is null || payload.OrdersData is null ||
            payload.ActiveDiscounts is null || payload.ReservationsData is null ||
            payload.OrderAccounting is null || payload.OrderAccounting.CustomerBonuses is null ||
            payload.OrderAccounting.PaidAmounts is null || payload.OrderAccounting.PaidCashbacks is null ||
            payload.ProductIdCounter < 0 || payload.OrderIdCounter < 0)
        {
            throw Invalid("Снимок магазина содержит отсутствующие или некорректные категории.");
        }

        var capacities = RestoreCapacities(settings);
        var products = RestoreProducts(payload.ProductsData);
        var warehouses = RestoreWarehouses(capacities, products, payload.WarehouseStock);
        var orders = RestoreOrders(payload.OrdersData);

        ValidateActiveDiscounts(payload.ActiveDiscounts, orders);
        ValidateReservations(payload.ReservationsData, payload.OrdersData);
        ValidateCounters(payload, products, payload.OrdersData);
        ValidateAccounting(payload.OrderAccounting, orders);

        var accounting = payload.OrderAccounting;
        var orderManager = OrderManager.Create(settings.MaxActiveOrders);
        orderManager.RestoreState(
            orders,
            accounting.Turnover,
            accounting.CustomerBonuses,
            accounting.PaidAmounts,
            accounting.PaidCashbacks);

        var mediator = new ShopMediator(warehouses, orderManager, new PriceManager(logger));
        mediator.RestoreReservations(payload.ReservationsData.Select(item =>
        {
            if (item is null)
            {
                throw Invalid("Снимок содержит пустую запись резервирования.");
            }

            return (item.OrderId, item.ProductId, item.Quantity);
        }));

        // Обновление глобальных счётчиков выполняется только после успешной проверки всего снимка.
        ProductId.EnsureAtLeast(payload.ProductIdCounter);
        OrderId.EnsureAtLeast(payload.OrderIdCounter);

        return new RestoredShopState(warehouses, orderManager, mediator);
    }

    private static Dictionary<string, int> RestoreCapacities(ShopSettingsData settings)
    {
        var capacities = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (warehouseName, capacity) in settings.WarehouseCapacities)
        {
            if (string.IsNullOrWhiteSpace(warehouseName) || capacity <= 0 ||
                !capacities.TryAdd(warehouseName.Trim(), capacity))
            {
                throw Invalid("Снимок содержит недопустимое или повторяющееся имя склада/вместимость.");
            }
        }

        if (!capacities.TryGetValue(WarehouseRegistry.MainName, out var mainCapacity) ||
            mainCapacity != settings.WarehouseLoadLimit)
        {
            throw Invalid("Вместимость основного склада не совпадает с настройками.");
        }

        return capacities;
    }

    private static Dictionary<int, Product> RestoreProducts(IReadOnlyCollection<ProductData> productsData)
    {
        var products = new Dictionary<int, Product>();
        foreach (var productData in productsData)
        {
            if (productData is null)
            {
                throw Invalid("Снимок содержит пустую запись товара.");
            }

            var product = ProductSnapshotFactory.Restore(productData);
            if (!products.TryAdd(product.Id.Value, product))
            {
                throw Invalid($"Повторяется ID товара {product.Id}.");
            }
        }

        return products;
    }

    private static WarehouseRegistry RestoreWarehouses(
        IReadOnlyDictionary<string, int> capacities,
        IReadOnlyDictionary<int, Product> products,
        IReadOnlyCollection<WarehouseStockData> stockData)
    {
        var productsByWarehouse = capacities.Keys.ToDictionary(
            name => name,
            _ => new List<Product>(),
            StringComparer.OrdinalIgnoreCase);
        var stockedProductIds = new HashSet<int>();

        foreach (var stock in stockData)
        {
            if (stock is null ||
                string.IsNullOrWhiteSpace(stock.WarehouseId) ||
                !productsByWarehouse.TryGetValue(stock.WarehouseId, out var warehouseProducts) ||
                !products.TryGetValue(stock.ProductId, out var product) ||
                stock.Quantity < 0 || stock.Quantity != product.Quantity.Value ||
                !stockedProductIds.Add(stock.ProductId))
            {
                throw Invalid("Складские остатки не соответствуют каталогу товаров.");
            }

            warehouseProducts.Add(product);
            if (warehouseProducts.Count > capacities[stock.WarehouseId])
            {
                throw Invalid($"Склад '{stock.WarehouseId}' превышает сохранённую вместимость.");
            }
        }

        if (stockedProductIds.Count != products.Count)
        {
            throw Invalid("Не для всех товаров снимка указано размещение на складе.");
        }

        var restoredWarehouses = productsByWarehouse.Select(pair =>
            new KeyValuePair<string, Warehouse>(
                pair.Key,
                Warehouse.Create(pair.Value, capacities[pair.Key])));

        return new WarehouseRegistry(restoredWarehouses);
    }

    private static List<Order> RestoreOrders(IReadOnlyCollection<OrderData> ordersData)
    {
        var orders = new List<Order>(ordersData.Count);
        var orderIds = new HashSet<int>();

        foreach (var data in ordersData)
        {
            if (data is null || data.Id <= 0 || !orderIds.Add(data.Id) ||
                string.IsNullOrWhiteSpace(data.Customer) || string.IsNullOrWhiteSpace(data.Region) ||
                string.IsNullOrWhiteSpace(data.DeliveryType) || string.IsNullOrWhiteSpace(data.DeliveryRegion) ||
                !Enum.IsDefined(data.Status) || data.CreatedAt == default ||
                data.Items is null || data.Items.Count == 0 || data.AppliedDiscounts is null)
            {
                throw Invalid("Снимок содержит некорректный заказ.");
            }

            var items = data.Items.Select(DiscountSnapshotFactory.Restore).ToList();
            var discounts = data.AppliedDiscounts.Select(discount =>
            {
                if (discount is null || discount.OrderId != data.Id ||
                    discount.IsActive != IsActive(data.Status))
                {
                    throw Invalid("Скидка заказа имеет неверную связь или состояние.");
                }

                return DiscountSnapshotFactory.Restore(discount);
            }).ToList();

            var payment = RestorePayment(data.Payment);
            if ((data.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered) && payment is null)
            {
                throw Invalid("У оплаченного заказа отсутствуют сохранённые финансовые итоги.");
            }

            var delivery = ShopSnapshotFactory.RestoreDelivery(data.DeliveryType, data.DeliveryRegion);
            orders.Add(Order.Restore(
                OrderId.FromValue(data.Id),
                data.Customer,
                data.Region,
                items,
                delivery,
                data.Status,
                data.CreatedAt,
                discounts,
                payment));
        }

        return orders;
    }

    private static OrderPaymentSnapshot? RestorePayment(OrderPaymentData? data)
    {
        if (data is null)
        {
            return null;
        }

        if (!Enum.IsDefined(data.Currency) || data.ProductsPrice < 0 || data.DeliveryPrice < 0 ||
            data.TotalPrice < 0 || data.Cashback < 0)
        {
            throw Invalid("Финансовые итоги заказа содержат некорректные значения.");
        }

        var productsPrice = Price.Create(data.ProductsPrice, data.Currency);
        var deliveryPrice = Price.Create(data.DeliveryPrice, data.Currency);
        var totalPrice = Price.Create(data.TotalPrice, data.Currency);
        var cashback = Price.Create(data.Cashback, data.Currency);
        if (totalPrice != productsPrice + deliveryPrice)
        {
            throw Invalid("Итоговая сумма заказа не совпадает с суммой товаров и доставки.");
        }

        return new OrderPaymentSnapshot(productsPrice, deliveryPrice, totalPrice, cashback);
    }

    private static void ValidateAccounting(OrderAccountingData accounting, IReadOnlyCollection<Order> orders)
    {
        var ordersById = orders.ToDictionary(order => order.Id.Value);
        var expectedPaidIds = orders
            .Where(order => order.Status is OrderStatus.Paid or OrderStatus.Shipped)
            .Select(order => order.Id.Value)
            .Order()
            .ToArray();

        if (!accounting.PaidAmounts.Keys.Order().SequenceEqual(expectedPaidIds) ||
            !accounting.PaidCashbacks.Keys.Order().SequenceEqual(expectedPaidIds))
        {
            throw Invalid("Список оплат не соответствует статусам заказов.");
        }

        foreach (var orderId in expectedPaidIds)
        {
            var order = ordersById[orderId];
            var payment = order.PaymentSnapshot
                ?? throw Invalid($"У заказа {orderId} отсутствует сохранённая оплата.");

            if (accounting.PaidAmounts[orderId] != payment.TotalPrice.Value ||
                accounting.PaidCashbacks[orderId] != payment.Cashback.Value)
            {
                throw Invalid($"Финансовая статистика не соответствует заказу {orderId}.");
            }
        }

        var expectedTurnover = orders
            .Where(order => order.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered)
            .Sum(order => order.PaymentSnapshot is { } payment ? payment.TotalPrice.Value : 0m);
        if (accounting.Turnover != expectedTurnover)
        {
            throw Invalid("Оборот магазина не соответствует истории оплаченных заказов.");
        }

        var expectedBonuses = orders
            .Where(order => order.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered)
            .GroupBy(order => order.Customer, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(order =>
                    order.PaymentSnapshot is { } payment ? payment.Cashback.Value : 0m),
                StringComparer.OrdinalIgnoreCase);

        var actualBonuses = new Dictionary<string, decimal>(
            accounting.CustomerBonuses, StringComparer.OrdinalIgnoreCase);
        foreach (var (customer, amount) in expectedBonuses)
        {
            if (actualBonuses.GetValueOrDefault(customer) != amount)
            {
                throw Invalid($"Баланс бонусов клиента '{customer}' не соответствует истории заказов.");
            }
        }

        var knownCustomers = orders
            .Select(order => order.Customer)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (accounting.CustomerBonuses.Any(pair =>
                string.IsNullOrWhiteSpace(pair.Key) || pair.Value < 0 ||
                !knownCustomers.Contains(pair.Key) ||
                !expectedBonuses.ContainsKey(pair.Key) && pair.Value != 0m))
        {
            throw Invalid("Снимок содержит некорректные или неподтверждённые бонусы клиентов.");
        }
    }

    private static void ValidateActiveDiscounts(
        IReadOnlyCollection<DiscountData> activeDiscounts,
        IReadOnlyCollection<Order> orders)
    {
        var expected = orders
            .Where(order => IsActive(order.Status))
            .SelectMany(order => order.Discounts.Select(discount =>
                JsonSerializer.Serialize(DiscountSnapshotFactory.Capture(discount, order.Id.Value, isActive: true))))
            .Order(StringComparer.Ordinal)
            .ToArray();

        var actual = activeDiscounts.Select(discount =>
            {
                if (discount is null || discount.OrderId is null || !discount.IsActive)
                {
                    throw Invalid("Активная скидка не связана с активным заказом.");
                }

                _ = DiscountSnapshotFactory.Restore(discount);
                return JsonSerializer.Serialize(discount);
            })
            .Order(StringComparer.Ordinal)
            .ToArray();

        if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
        {
            throw Invalid("Набор активных скидок не соответствует заказам снимка.");
        }
    }

    private static void ValidateReservations(
        IReadOnlyCollection<ReservationData> reservations,
        IReadOnlyCollection<OrderData> orders)
    {
        var ordersById = orders.ToDictionary(order => order.Id);
        var seen = new HashSet<(int OrderId, int ProductId)>();
        foreach (var reservation in reservations)
        {
            if (reservation is null ||
                !ordersById.TryGetValue(reservation.OrderId, out var order) ||
                order.Status is not (OrderStatus.Pending or OrderStatus.Paid) ||
                reservation.ProductId <= 0 || reservation.Quantity <= 0 ||
                !seen.Add((reservation.OrderId, reservation.ProductId)) ||
                !order.Items.Any(item => item.ProductId == reservation.ProductId && item.Quantity == reservation.Quantity))
            {
                throw Invalid("Резервирование не соответствует строкам активного заказа.");
            }
        }
    }

    private static void ValidateCounters(
        ShopSnapshotPayload payload,
        IReadOnlyDictionary<int, Product> products,
        IReadOnlyCollection<OrderData> orders)
    {
        var highestProductId = products.Keys
            .Concat(orders.SelectMany(order => order.Items.Select(item => item.ProductId)))
            .DefaultIfEmpty()
            .Max();
        var highestOrderId = orders.Select(order => order.Id).DefaultIfEmpty().Max();

        if (payload.ProductIdCounter < highestProductId || payload.OrderIdCounter < highestOrderId)
        {
            throw Invalid("Счётчики ID снимка меньше используемых идентификаторов.");
        }
    }

    private static bool IsActive(OrderStatus status) =>
        status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Shipped;

    private static ArgumentException Invalid(string message) => new(message);
}
