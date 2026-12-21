using System.Security.Cryptography;
using System.Text.Json;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.Integration;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;

namespace ECommerce.Application.Persistence;

internal static class ShopSnapshotFactory
{
    public static ShopMemento Capture(ShopFacade facade)
    {
        ArgumentNullException.ThrowIfNull(facade);
        var warehouses = facade.Mediator.Warehouses;
        var products = warehouses
            .SelectMany(pair => pair.Value.Products)
            .Select(ProductSnapshotFactory.Capture)
            .ToList();
        var stock = warehouses
            .SelectMany(pair => pair.Value.Products.Select(product =>
                new WarehouseStockData(pair.Key, product.Id.Value, product.Quantity.Value)))
            .ToList();
        var orders = facade.Orders.Orders.Select(order => new OrderData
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
                    discount, order.Id.Value, IsActive(order.Status)))
                .ToList()
        }).ToList();
        var activeDiscounts = orders
            .Where(order => IsActive(order.Status))
            .SelectMany(order => order.AppliedDiscounts)
            .ToList();
        var settings = new ShopSettingsData
        {
            MaxActiveOrders = facade.Orders.MaxActiveOrders,
            WarehouseLoadLimit = warehouses["main"].MaxSize,
            WarehouseCapacities = warehouses.ToDictionary(pair => pair.Key, pair => pair.Value.MaxSize,
                StringComparer.OrdinalIgnoreCase)
        };
        var reservations = facade.Mediator.GetReservationSnapshot()
            .Select(reservation => new ReservationData(
                reservation.OrderId, reservation.ProductId, reservation.Quantity))
            .ToList();
        var highestProductId = products.Select(product => product.Id)
            .Concat(orders.SelectMany(order => order.Items.Select(item => item.ProductId)))
            .DefaultIfEmpty()
            .Max();
        var orderAccounting = new OrderAccountingData
        {
            Turnover = facade.Orders.Turnover,
            CustomerBonuses = facade.Orders.BonusBalances.ToDictionary(pair => pair.Key, pair => pair.Value,
                StringComparer.OrdinalIgnoreCase),
            PaidAmounts = facade.Orders.PaidAmounts.ToDictionary(pair => pair.Key.Value, pair => pair.Value),
            PaidCashbacks = facade.Orders.PaidCashbacks.ToDictionary(pair => pair.Key.Value, pair => pair.Value)
        };

        var memento = new ShopMemento(new ShopSnapshotPayload
        {
            ProductsData = products,
            WarehouseStock = stock,
            OrdersData = orders,
            ActiveDiscounts = activeDiscounts,
            ReservationsData = reservations,
            OrderAccounting = orderAccounting,
            ShopSettings = settings,
            ProductIdCounter = Math.Max(ProductId.CurrentMax, highestProductId),
            OrderIdCounter = Math.Max(OrderId.CurrentMax, orders.Select(order => order.Id).DefaultIfEmpty().Max())
        });
        var serialized = JsonSerializer.Serialize(memento.CopyPayload(), new JsonSerializerOptions(JsonSerializerDefaults.General));
        var checksum = Convert.ToHexString(SHA256.HashData(FileValidator.Utf8.GetBytes(serialized)));
        return memento.WithChecksum(checksum);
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
            _ => throw new ArgumentException($"Неподдерживаемый способ доставки: {delivery.GetType().Name}.", nameof(delivery))
        };
    }

    internal static IDelivery RestoreDelivery(string type, string region) => type switch
    {
        "courier" => new CourierDeliver(region),
        "post" => new PostDelivery(region),
        "pickup" => new PickupDelivery(region),
        _ => throw new ArgumentException($"Неизвестный способ доставки '{type}'.", nameof(type))
    };

    private static bool IsActive(OrderStatus status) =>
        status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped;
}
