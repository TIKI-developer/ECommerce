using System.Security.Cryptography;
using System.Text.Json;
using ECommerce.Application;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;

namespace ECommerce.Persistence;

internal static class ShopSnapshotFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General);

    public static ShopMemento Capture(ShopFacade facade)
    {
        ArgumentNullException.ThrowIfNull(facade);

        var warehouses = facade.Warehouses.Warehouses
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var products = warehouses
            .SelectMany(pair => pair.Value.Products)
            .OrderBy(product => product.Id.Value)
            .Select(ProductSnapshotFactory.Capture)
            .ToList();

        var stock = warehouses
            .SelectMany(pair => pair.Value.Products.Select(product =>
                new WarehouseStockData(pair.Key, product.Id.Value, product.Quantity.Value)))
            .OrderBy(item => item.WarehouseId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.ProductId)
            .ToList();

        var orders = facade.Orders.Orders
            .OrderBy(order => order.Id.Value)
            .Select(CaptureOrder)
            .ToList();

        var activeDiscounts = orders
            .Where(order => order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Shipped)
            .SelectMany(order => order.AppliedDiscounts)
            .ToList();

        var settings = new ShopSettingsData
        {
            MaxActiveOrders = facade.Orders.MaxActiveOrders,
            WarehouseLoadLimit = facade.Warehouses.Main.MaxSize,
            WarehouseCapacities = warehouses.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.MaxSize,
                StringComparer.OrdinalIgnoreCase)
        };

        var reservations = facade.Mediator.GetReservationSnapshot()
            .Select(reservation => new ReservationData(
                reservation.OrderId,
                reservation.ProductId,
                reservation.Quantity))
            .OrderBy(reservation => reservation.OrderId)
            .ThenBy(reservation => reservation.ProductId)
            .ToList();

        var highestProductId = products.Select(product => product.Id)
            .Concat(orders.SelectMany(order => order.Items.Select(item => item.ProductId)))
            .DefaultIfEmpty()
            .Max();
        var highestOrderId = orders.Select(order => order.Id).DefaultIfEmpty().Max();

        var accounting = new OrderAccountingData
        {
            Turnover = facade.Orders.Turnover,
            CustomerBonuses = facade.Orders.BonusBalances
                .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase),
            PaidAmounts = facade.Orders.PaidAmounts
                .OrderBy(pair => pair.Key.Value)
                .ToDictionary(pair => pair.Key.Value, pair => pair.Value),
            PaidCashbacks = facade.Orders.PaidCashbacks
                .OrderBy(pair => pair.Key.Value)
                .ToDictionary(pair => pair.Key.Value, pair => pair.Value)
        };

        var memento = new ShopMemento(new ShopSnapshotPayload
        {
            ProductsData = products,
            WarehouseStock = stock,
            OrdersData = orders,
            ActiveDiscounts = activeDiscounts,
            ReservationsData = reservations,
            OrderAccounting = accounting,
            ShopSettings = settings,
            ProductIdCounter = Math.Max(ProductId.CurrentMax, highestProductId),
            OrderIdCounter = Math.Max(OrderId.CurrentMax, highestOrderId)
        });

        var payload = JsonSerializer.Serialize(memento.CopyPayload(), JsonOptions);
        var checksum = Convert.ToHexString(SHA256.HashData(FileValidator.Utf8.GetBytes(payload)));
        return memento.WithChecksum(checksum);
    }

    private static OrderData CaptureOrder(Order order)
    {
        var payment = order.PaymentSnapshot;
        return new OrderData
        {
            Id = order.Id.Value,
            Customer = order.Customer,
            Region = order.Region,
            Status = order.Status,
            DeliveryType = GetDeliveryType(order.Delivery),
            DeliveryRegion = order.Delivery.Region,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(DiscountSnapshotFactory.Capture).ToList(),
            AppliedDiscounts = order.Discounts
                .Select(discount => DiscountSnapshotFactory.Capture(
                    discount,
                    order.Id.Value,
                    order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Shipped))
                .ToList(),
            Payment = payment is null
                ? null
                : new OrderPaymentData(
                    payment.Value.ProductsPrice.Value,
                    payment.Value.DeliveryPrice.Value,
                    payment.Value.TotalPrice.Value,
                    payment.Value.Cashback.Value,
                    payment.Value.TotalPrice.Currency)
        };
    }

    internal static string GetDeliveryType(IDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        if (delivery is DeliveryProxy proxy)
        {
            delivery = proxy.RealDelivery;
        }

        return delivery switch
        {
            CourierDeliver => "courier",
            PostDelivery => "post",
            PickupDelivery => "pickup",
            _ => throw new ArgumentException(
                $"Неподдерживаемый способ доставки: {delivery.GetType().Name}.", nameof(delivery))
        };
    }

    internal static IDelivery RestoreDelivery(string type, string region) => type switch
    {
        "courier" => new CourierDeliver(region),
        "post" => new PostDelivery(region),
        "pickup" => new PickupDelivery(region),
        _ => throw new ArgumentException($"Неизвестный способ доставки '{type}'.", nameof(type))
    };
}
