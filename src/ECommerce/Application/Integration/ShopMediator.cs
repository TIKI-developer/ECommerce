using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

/// <summary>
/// Посредник: координирует склад, заказы и доставку, которые не знают друг о друге.
/// Остаток списывается при создании заказа и возвращается при отмене.
/// </summary>
public sealed class ShopMediator
{
    private readonly WarehouseRegistry _warehouses;
    private readonly OrderManager _orders;

    // Резервы ещё не отправленных заказов.
    private readonly Dictionary<OrderId, IReadOnlyList<OrderLineRequest>> _reservations = [];

    public ShopMediator(WarehouseRegistry warehouses, OrderManager orders)
    {
        ArgumentNullException.ThrowIfNull(warehouses);
        ArgumentNullException.ThrowIfNull(orders);
        _warehouses = warehouses;
        _orders = orders;
    }

    public void AddProduct(Product product) => _warehouses.Main.AddProduct(product);

    public void RemoveProduct(ProductId id)
    {
        var warehouse = _warehouses.FindOwner(id);
        EnsureNotReserved(id);
        warehouse.RemoveById(id);
    }

    public void TransferProduct(ProductId id, string targetWarehouse)
    {
        var target = _warehouses.Get(targetWarehouse);
        var source = _warehouses.FindOwner(id);
        EnsureNotReserved(id);
        source.TransferTo(id, target);
    }

    public void ChangePrice(ProductId id, Price price) =>
        UpdateProduct(id, product => product.SetPrice(price));

    public void ChangeQuantity(ProductId id, int delta)
    {
        if (delta == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Изменение остатка не может быть нулевым.");
        }

        // Резерв уже списан из остатка, поэтому изменение свободного остатка его не затрагивает.
        UpdateProduct(id, product =>
        {
            if (delta > 0)
            {
                product.IncreaseQuantity(delta);
            }
            else
            {
                product.DecreaseQuantity(checked(-delta));
            }
        });
    }

    public Order CreateOrder(string customer,
                             IReadOnlyCollection<OrderLineRequest> lines,
                             IDelivery delivery,
                             IReadOnlyCollection<IDiscount> discounts,
                             string region)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(discounts);

        // 1. Все проверки выполняются до изменения состояния.
        var items = BuildItems(lines);
        var order = Order.Create(customer, items, delivery, region);
        foreach (var discount in discounts)
        {
            order.RegisterDiscount(discount);
        }

        if (!order.Delivery.IsAvailable(order))
        {
            throw new InvalidOperationException("Выбранная доставка недоступна для этого заказа.");
        }

        // 2. Регистрация (может отказать по лимиту) и только затем списание.
        _orders.Register(order);
        foreach (var line in lines)
        {
            ChangeQuantity(line.ProductId, -line.Quantity);
        }

        _reservations.Add(order.Id, [.. lines]);
        return order;
    }

    /// <returns>false, если заказ уже был оплачен.</returns>
    public bool Pay(OrderId id)
    {
        var order = _orders.GetOrderById(id);
        if (order.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered)
        {
            return false;
        }

        order.Status = OrderStatus.Paid;
        return true;
    }

    /// <returns>false, если заказ уже был отправлен.</returns>
    public bool Ship(OrderId id)
    {
        var order = _orders.GetOrderById(id);
        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            return false;
        }

        if (order.Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException("Отправить можно только оплаченный заказ.");
        }

        // Перед отправкой доступность проверяется заново, а не берётся из кеша.
        (order.Delivery as DeliveryProxy)?.Invalidate();
        if (!order.Delivery.IsAvailable(order))
        {
            throw new InvalidOperationException("Доставка недоступна, заказ не отправлен.");
        }

        order.Status = OrderStatus.Shipped;
        _reservations.Remove(id);
        return true;
    }

    /// <returns>false, если получение уже было подтверждено.</returns>
    public bool Deliver(OrderId id)
    {
        var order = _orders.GetOrderById(id);
        if (order.Status == OrderStatus.Delivered)
        {
            return false;
        }

        if (order.Status != OrderStatus.Shipped)
        {
            throw new InvalidOperationException("Подтвердить доставку можно только для отправленного заказа.");
        }

        order.Status = OrderStatus.Delivered;
        return true;
    }

    /// <returns>false, если заказ уже был отменён.</returns>
    public bool Cancel(OrderId id)
    {
        var order = _orders.GetOrderById(id);
        if (order.Status == OrderStatus.Cancelled)
        {
            return false;
        }

        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            throw new InvalidOperationException("Отменить отправленный заказ нельзя.");
        }

        order.Status = OrderStatus.Cancelled;
        if (_reservations.Remove(id, out var lines))
        {
            foreach (var line in lines)
            {
                ChangeQuantity(line.ProductId, line.Quantity);
            }
        }

        return true;
    }

    private List<ProductItem> BuildItems(IReadOnlyCollection<OrderLineRequest> lines)
    {
        if (lines.Count == 0)
        {
            throw new ArgumentException("Заказ должен содержать хотя бы одну позицию.");
        }

        if (lines.DistinctBy(line => line.ProductId).Count() != lines.Count)
        {
            throw new InvalidOperationException("Один товар указан в заказе дважды.");
        }

        var items = new List<ProductItem>();
        foreach (var line in lines)
        {
            if (line.Quantity <= 0)
            {
                throw new ArgumentException("Количество в позиции должно быть положительным.");
            }

            var product = _warehouses.Main.FindById(line.ProductId)
                ?? throw new KeyNotFoundException($"Товар {line.ProductId} не найден на основном складе.");

            if (product.Quantity.Value < line.Quantity)
            {
                throw new InvalidOperationException(
                    $"Недостаточно товара {product.Id}: доступно {product.Quantity}, требуется {line.Quantity}.");
            }

            var type = ProductType.Create(product.GetType().Name, product.Weight, product.Price);
            items.Add(ProductItem.Create(product.Id, Quantity.Create(line.Quantity), product.Price, type));
        }

        return items;
    }

    // Склад отдаёт копии товаров, поэтому изменённую копию нужно вернуть обратно.
    private void UpdateProduct(ProductId id, Action<Product> change)
    {
        var warehouse = _warehouses.FindOwner(id);
        var product = warehouse.FindById(id)!;
        change(product);
        warehouse.UpdateProduct(product);
    }

    private void EnsureNotReserved(ProductId id)
    {
        if (_reservations.Values.Any(lines => lines.Any(line => line.ProductId == id)))
        {
            throw new InvalidOperationException("Товар зарезервирован активным заказом.");
        }
    }
}
