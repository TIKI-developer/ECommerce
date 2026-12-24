using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Application;

/// <summary>
/// Посредник: координирует склад, заказы и доставку, которые не знают друг о друге.
/// Остаток списывается при создании заказа и возвращается при отмене.
/// </summary>
public sealed class ShopMediator
{
    private readonly WarehouseRegistry _warehouses;
    private readonly OrderManager _orders;
    private readonly PriceManager _prices;

    // Резервы ещё не отправленных заказов.
    private readonly Dictionary<OrderId, IReadOnlyList<OrderLineRequest>> _reservations = [];

    public ShopMediator(WarehouseRegistry warehouses, OrderManager orders, PriceManager prices)
    {
        ArgumentNullException.ThrowIfNull(warehouses);
        ArgumentNullException.ThrowIfNull(orders);
        _warehouses = warehouses;
        _orders = orders;
        _prices = prices;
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
        _prices.ChangePrice(_warehouses.FindOwner(id), id, price);

    public void ChangeQuantity(ProductId id, int delta)
    {
        if (delta == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Изменение остатка не может быть нулевым.");
        }

        // Резерв уже списан из остатка, поэтому изменение свободного остатка его не затрагивает.
        var warehouse = _warehouses.FindOwner(id);
        if (delta > 0)
        {
            warehouse.Receive(id, delta);
        }
        else
        {
            warehouse.WriteOff(id, checked(-delta));
        }
    }

    public Order CreateOrder(string customer,
                             IReadOnlyCollection<OrderLineRequest> lines,
                             IDelivery delivery,
                             IReadOnlyCollection<IDiscount> discounts,
                             string region)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(discounts);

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

        _orders.Register(order);
        foreach (var line in lines)
        {
            _warehouses.Main.Reserve(line.ProductId, line.Quantity);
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

        (order.Delivery as DeliveryProxy)?.Invalidate();
        if (!order.Delivery.IsAvailable(order))
        {
            throw new InvalidOperationException($"Доставка недоступна, заказ {id} не отправлен.");
        }

        order.Status = OrderStatus.Shipped;
        if (_reservations.Remove(id, out var shipped))
        {
            foreach (var line in shipped)
            {
                _warehouses.Main.ConfirmShipment(line.ProductId, line.Quantity);
            }
        }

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
                _warehouses.Main.Release(line.ProductId, line.Quantity);
            }
        }

        return true;
    }


    internal IReadOnlyList<(int OrderId, int ProductId, int Quantity)> GetReservationSnapshot() =>
        _reservations
            .SelectMany(pair => pair.Value.Select(line => (
                OrderId: pair.Key.Value,
                ProductId: line.ProductId.Value,
                Quantity: line.Quantity)))
            .OrderBy(item => item.OrderId)
            .ThenBy(item => item.ProductId)
            .ToArray();

    internal void RestoreReservations(IEnumerable<(int OrderId, int ProductId, int Quantity)> reservations)
    {
        ArgumentNullException.ThrowIfNull(reservations);
        _reservations.Clear();

        foreach (var reservation in reservations)
        {
            var orderId = OrderId.FromValue(reservation.OrderId);
            var productId = new ProductId(reservation.ProductId);
            if (reservation.Quantity <= 0)
            {
                throw new ArgumentException("Количество в резервировании должно быть положительным.", nameof(reservations));
            }

            var order = _orders.GetOrderById(orderId);
            if (_warehouses.Main.FindById(productId) is null ||
                order.Status is not (OrderStatus.Pending or OrderStatus.Paid) ||
                !order.Items.Any(item => item.Id == productId && item.Quantity.Value == reservation.Quantity))
            {
                throw new ArgumentException("Резервирование не соответствует активному заказу.", nameof(reservations));
            }

            if (!_reservations.TryGetValue(orderId, out var current))
            {
                current = new List<OrderLineRequest>();
                _reservations.Add(orderId, current);
            }

            if (current.Any(item => item.ProductId == productId))
            {
                throw new ArgumentException("Товар дважды указан в резервировании заказа.", nameof(reservations));
            }

            _reservations[orderId] = current.Append(
                new OrderLineRequest(productId, reservation.Quantity)).ToArray();
        }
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
                    $"Недостаточно товара {product.Name} (ID {product.Id}): доступно {product.Quantity}, требуется {line.Quantity}.");
            }

            var type = ProductType.Create(product.GetType().Name, product.Weight, product.Price);
            items.Add(ProductItem.Create(product.Id, Quantity.Create(line.Quantity), product.Price, type));
        }

        return items;
    }

    private void EnsureNotReserved(ProductId id)
    {
        if (_reservations.Values.Any(lines => lines.Any(line => line.ProductId == id)))
        {
            throw new InvalidOperationException("Товар зарезервирован активным заказом.");
        }
    }
}
