using ECommerce.Application.DiscountContext;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed record OrderLineRequest(ProductId ProductId, int Quantity);

public sealed class ShopMediator
{
    private readonly Warehouse _warehouse;
    private readonly OrderManager _orderManager;
    private readonly Dictionary<OrderId, List<(Product Product, int Quantity)>> _reservations = [];

    public ShopMediator(Warehouse warehouse, OrderManager orderManager)
    {
        _warehouse = warehouse;
        _orderManager = orderManager;
    }

    public void Deliver(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status == OrderStatus.Delivered)
        {
            return;
        }

        if (order.Status != OrderStatus.Shipped)
        {
            throw new InvalidOperationException("Подтвердить доставку можно только для отправленного заказа.");
        }

        order.Status = OrderStatus.Delivered;
    }

    public Order CreateOrder(string customer, IReadOnlyCollection<OrderLineRequest> lines,
        IDelivery delivery, IDiscount? discount, string region)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customer);
        ArgumentNullException.ThrowIfNull(delivery);
        if (lines.Count == 0)
        {
            throw new ArgumentException("Заказ должен содержать хотя бы одну позицию.", nameof(lines));
        }

        var selected = new List<(Product Product, int Quantity)>();
        foreach (var line in lines)
        {
            if (line.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lines), "Количество позиции должно быть положительным.");
            }

            var product = _warehouse.FindById(line.ProductId);
            if (selected.Any(item => item.Product.Id == product.Id))
            {
                throw new InvalidOperationException($"Товар {product.Id} указан в заказе повторно.");
            }

            if (product.Quantity.Value < line.Quantity)
            {
                throw new InvalidOperationException(
                    $"Недостаточно товара {product.Id}: доступно {product.Quantity.Value}, требуется {line.Quantity}.");
            }

            selected.Add((product, line.Quantity));
        }

        foreach (var item in selected)
        {
            item.Product.Quantity.Decrement(item.Quantity);
        }

        var restored = false;
        try
        {
            var items = selected.Select(item =>
            {
                var type = GetOrCreateProductType(item.Product);
                return ProductItem.Create(item.Product.Id, Quantity.Create(item.Quantity), item.Product.Price, type);
            }).ToList();

            var order = _orderManager.CreateOrder(customer, items, delivery, region);
            if (!order.Delivery.IsAvailable(order))
            {
                Restore(selected);
                restored = true;
                order.Status = OrderStatus.Cancelled;
                throw new InvalidOperationException("Выбранная доставка недоступна для заказа.");
            }

            if (discount is not null)
            {
                order.RegisterDiscount(discount);
            }

            _reservations[order.Id] = selected;
            return order;
        }
        catch
        {
            if (!restored)
            {
                Restore(selected);
            }

            throw;
        }
    }

    public void Pay(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status == OrderStatus.Paid)
        {
            return;
        }

        order.Status = OrderStatus.Paid;
    }

    public void Ship(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status == OrderStatus.Shipped)
        {
            return;
        }

        if (!order.Delivery.IsAvailable(order))
        {
            throw new InvalidOperationException("Доставка недоступна; заказ не отправлен.");
        }

        order.Status = OrderStatus.Shipped;
    }

    public void Cancel(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status == OrderStatus.Cancelled)
        {
            return;
        }

        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            throw new InvalidOperationException("Отменить отправленный заказ нельзя.");
        }

        order.Status = OrderStatus.Cancelled;
        if (_reservations.Remove(order.Id, out var reservation))
        {
            Restore(reservation);
        }
    }

    public bool IsReserved(ProductId productId) =>
        _reservations.Values.Any(lines => lines.Any(line => line.Product.Id == productId));

    public Order GetOrder(OrderId id) => _orderManager.GetOrderById(id);

    private static ProductType GetOrCreateProductType(Product product)
    {
        var category = $"{product.Category}:{product.Id}";
        if (ProductType.Types.TryGetValue(category, out var existing))
        {
            return existing;
        }

        return ProductType.Create(category, product.Weight, product.Price);
    }

    private static void Restore(IEnumerable<(Product Product, int Quantity)> reservation)
    {
        foreach (var item in reservation)
        {
            item.Product.Quantity.Increment(item.Quantity);
        }
    }
}
