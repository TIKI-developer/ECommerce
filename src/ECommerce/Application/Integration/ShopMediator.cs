using ECommerce.Application.DiscountContext;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed record OrderLineRequest(ProductId ProductId, int Quantity);

public sealed class ShopMediator
{
    private readonly Warehouse _warehouse;
    private readonly OrderManager _orderManager;
    private readonly ILogger _logger;
    private readonly Dictionary<string, Warehouse> _warehouses = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<OrderId, List<(Product Product, int Quantity)>> _reservations = [];

    public ShopMediator(Warehouse warehouse, OrderManager orderManager, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(warehouse);
        ArgumentNullException.ThrowIfNull(orderManager);
        _warehouse = warehouse;
        _orderManager = orderManager;
        _logger = logger ?? new ConsoleLogger();
        _warehouses.Add("main", warehouse);
    }

    internal ShopMediator(
        IReadOnlyDictionary<string, Warehouse> warehouses,
        OrderManager orderManager,
        ILogger? logger = null)
        : this(warehouses.TryGetValue("main", out var main)
            ? main
            : throw new ArgumentException("Снимок должен содержать основной склад.", nameof(warehouses)), orderManager, logger)
    {
        _warehouses.Clear();
        foreach (var (name, warehouse) in warehouses)
        {
            _warehouses.Add(name, warehouse);
        }
    }

    public IReadOnlyDictionary<string, Warehouse> Warehouses =>
        new Dictionary<string, Warehouse>(_warehouses, StringComparer.OrdinalIgnoreCase);

    internal IEnumerable<(int OrderId, int ProductId, int Quantity)> GetReservationSnapshot() =>
        _reservations.SelectMany(pair => pair.Value.Select(item =>
            (pair.Key.Value, item.Product.Id.Value, item.Quantity)));

    internal void RestoreReservations(IEnumerable<(int OrderId, int ProductId, int Quantity)> reservations)
    {
        ArgumentNullException.ThrowIfNull(reservations);
        var restored = new Dictionary<OrderId, List<(Product Product, int Quantity)>>();
        foreach (var reservation in reservations)
        {
            if (reservation.OrderId <= 0 || reservation.ProductId <= 0 || reservation.Quantity <= 0)
            {
                throw new ArgumentException("Запись резервирования содержит недопустимое значение.", nameof(reservations));
            }

            var orderId = OrderId.FromValue(reservation.OrderId);
            var order = _orderManager.GetOrderById(orderId);
            if (order.Status == OrderStatus.Cancelled)
            {
                throw new ArgumentException("Отменённый заказ не может удерживать остаток.", nameof(reservations));
            }

            var productId = new ProductId(reservation.ProductId);
            var product = _warehouses.Values
                .FirstOrDefault(warehouse => warehouse.Products.Any(candidate => candidate.Id == productId))
                ?.FindById(productId)
                ?? throw new ArgumentException($"Для резервирования не найден товар {reservation.ProductId}.", nameof(reservations));
            if (!restored.TryGetValue(orderId, out var lines))
            {
                lines = [];
                restored.Add(orderId, lines);
            }

            if (lines.Any(line => line.Product.Id == product.Id))
            {
                throw new ArgumentException("В резервировании заказа повторяется товар.", nameof(reservations));
            }

            lines.Add((product, reservation.Quantity));
        }

        _reservations.Clear();
        foreach (var (orderId, lines) in restored)
        {
            _reservations.Add(orderId, lines);
            _orderManager.GetOrderById(orderId).SetCancellationHandler(candidate => Cancel(candidate.Id));
        }
    }

    public Warehouse GetWarehouse(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        return _warehouses.TryGetValue(name, out var warehouse)
            ? warehouse
            : throw new KeyNotFoundException($"Склад '{name}' не найден.");
    }

    public void AddWarehouse(string name, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (_warehouses.ContainsKey(name))
        {
            throw new InvalidOperationException($"Склад '{name}' уже существует.");
        }

        var warehouse = Warehouse.Create([], capacity, _logger);
        _warehouses.Add(name, warehouse);
        _logger.Log(LogEvent.Info("WAREHOUSE", $"Warehouse created: {warehouse}"));
    }

    public void RemoveWarehouse(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Equals("main", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Основной склад удалить нельзя.");
        }

        var warehouse = GetWarehouse(name);
        if (warehouse.Count != 0)
        {
            throw new InvalidOperationException("Нельзя удалить непустой склад.");
        }

        _warehouses.Remove(name);
        _logger.Log(LogEvent.Info("WAREHOUSE", $"Warehouse removed: {name}"));
    }

    public void AddProduct(Product product) => _warehouse.AddProduct(product);

    public void RemoveProduct(ProductId id)
    {
        EnsureNotReserved(id);
        _warehouse.RemoveById(id);
    }

    public Price ChangePrice(ProductId id, Price price)
    {
        var product = _warehouse.FindById(id);
        var previousPrice = product.Price;
        product.SetPrice(price);
        return previousPrice;
    }

    public int ChangeQuantity(ProductId id, int delta)
    {
        EnsureNotReserved(id);
        var product = _warehouse.FindById(id);
        if (delta > 0)
        {
            product.Quantity.Increment(delta);
        }
        else if (delta < 0)
        {
            if (delta == int.MinValue)
            {
                throw new ArgumentOutOfRangeException(nameof(delta));
            }

            product.Quantity.Decrement(-delta);
        }

        return product.Quantity.Value;
    }

    public void TransferProduct(ProductId id, Warehouse target)
    {
        EnsureNotReserved(id);
        _warehouse.TransferTo(id, target);
    }

    public void TransferProduct(ProductId id, string targetWarehouse) =>
        TransferProduct(id, "main", targetWarehouse);

    public void TransferProduct(ProductId id, string sourceWarehouse, string targetWarehouse)
    {
        EnsureNotReserved(id);
        GetWarehouse(sourceWarehouse).TransferTo(id, GetWarehouse(targetWarehouse));
    }

    public string FindWarehouseName(ProductId id)
    {
        foreach (var (name, warehouse) in _warehouses)
        {
            if (warehouse.Products.Any(product => product.Id == id))
            {
                return name;
            }
        }

        throw new KeyNotFoundException($"Товар с идентификатором {id} не найден ни на одном складе.");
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

        if (!order.HandleAction("deliver"))
        {
            throw new InvalidOperationException("Текущее состояние заказа не допускает доставку.");
        }
    }

    public Order CreateOrder(string customer, IReadOnlyCollection<OrderLineRequest> lines,
        IDelivery delivery, IDiscount? discount, string region)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customer);
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentNullException.ThrowIfNull(lines);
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

        var reservation = new List<(Product Product, int Quantity)>();
        Order? order = null;
        var committed = false;
        try
        {
            foreach (var item in selected)
            {
                item.Product.Quantity.Decrement(item.Quantity);
                reservation.Add(item);
            }

            var items = selected.Select(item =>
            {
                var type = ProductType.Create(
                    $"{item.Product.Category}:{item.Product.Id}",
                    item.Product.Weight,
                    item.Product.Price);
                return ProductItem.Create(item.Product.Id, Quantity.Create(item.Quantity), item.Product.Price, type);
            }).ToList();

            order = _orderManager.CreateOrder(customer, items, delivery, region);
            order.SetCancellationHandler(candidate => Cancel(candidate.Id));
            if (!order.Delivery.IsAvailable(order))
            {
                throw new InvalidOperationException("Выбранная доставка недоступна для заказа.");
            }

            if (discount is not null)
            {
                order.RegisterDiscount(discount);
            }

            _reservations.Add(order.Id, reservation);
            committed = true;
            return order;
        }
        catch
        {
            if (!committed)
            {
                Restore(reservation);
                CancelFailedOrder(order);
            }

            throw;
        }
    }

    private void CancelFailedOrder(Order? order)
    {
        if (order is null || order.Status != OrderStatus.Pending)
        {
            return;
        }

        try
        {
            order.Status = OrderStatus.Cancelled;
        }
        catch (Exception exception)
        {
            _logger.Log(LogEvent.Error("ERROR", exception.Message));
        }
    }

    public void Pay(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status is OrderStatus.Paid or OrderStatus.Packed)
        {
            return;
        }

        if (!order.HandleAction("pay"))
        {
            throw new InvalidOperationException("Текущее состояние заказа не допускает оплату.");
        }
    }

    public void Pack(OrderId orderId)
    {
        var order = GetOrder(orderId);
        if (order.Status == OrderStatus.Packed) return;
        if (!order.HandleAction("pack"))
        {
            throw new InvalidOperationException("Упаковать можно только оплаченный заказ.");
        }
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

        if (order.Status == OrderStatus.Paid)
        {
            order.Status = OrderStatus.Shipped;
        }
        else if (!order.HandleAction("ship"))
        {
            throw new InvalidOperationException("Отправить можно только оплаченный или упакованный заказ.");
        }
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

        try
        {
            order.Status = OrderStatus.Cancelled;
        }
        finally
        {
            if (order.Status == OrderStatus.Cancelled && _reservations.Remove(order.Id, out var reservation))
            {
                Restore(reservation);
            }
        }
    }

    public bool IsReserved(ProductId productId) =>
        _reservations.Values.Any(lines => lines.Any(line => line.Product.Id == productId));

    private void EnsureNotReserved(ProductId productId)
    {
        if (IsReserved(productId))
        {
            throw new InvalidOperationException("Нельзя изменить товар, зарезервированный активным заказом.");
        }
    }

    public Order GetOrder(OrderId id) => _orderManager.GetOrderById(id);

    private static void Restore(IEnumerable<(Product Product, int Quantity)> reservation)
    {
        foreach (var item in reservation)
        {
            item.Product.Quantity.Increment(item.Quantity);
        }
    }
}
