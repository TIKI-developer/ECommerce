using ECommerce.Application.DiscountContext;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed class ShopFacade : IDisposable
{
    private readonly Stack<IShopCommand> _undoHistory = [];
    private readonly ShopMediator _mediator;
    private readonly Warehouse _warehouse;
    private readonly OrderManager _orders;
    private readonly LoggingProxy _logger;

    public ShopFacade(Warehouse warehouse, OrderManager orders, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(warehouse);
        ArgumentNullException.ThrowIfNull(orders);
        _warehouse = warehouse;
        _orders = orders;
        _logger = logger as LoggingProxy ?? new LoggingProxy(logger);
        _warehouse.SetLogger(_logger);
        _orders.SetLogger(_logger);
        _mediator = new ShopMediator(warehouse, orders, _logger);
    }

    public Warehouse Warehouse => _warehouse;
    public OrderManager Orders => _orders;
    public ShopMediator Mediator => _mediator;
    public ILogger Logger => _logger;

    public void AddProduct(Product product)
    {
        _mediator.AddProduct(product);
    }

    public void AddWarehouse(string name, int capacity) => _mediator.AddWarehouse(name, capacity);

    public void RemoveProduct(ProductId id)
    {
        _mediator.RemoveProduct(id);
    }

    public void ChangePrice(ProductId id, Price price)
    {
        var productName = _warehouse.FindById(id).Name;
        var oldPrice = _mediator.ChangePrice(id, price);
        _logger.Log(LogEvent.Info("PRICE", $"{productName}: {oldPrice} -> {price}"));
    }

    public void ChangeQuantity(ProductId id, int delta)
    {
        var productName = _warehouse.FindById(id).Name;
        var quantity = _mediator.ChangeQuantity(id, delta);
        _logger.Log(LogEvent.Info("WAREHOUSE", $"Product {productName} quantity changed by {delta}, stock={quantity}"));
    }

    public void Transfer(ProductId id, Warehouse target)
    {
        _mediator.TransferProduct(id, target);
    }

    public void TransferProduct(ProductId id, string targetWarehouse) =>
        _mediator.TransferProduct(id, targetWarehouse);

    public Order CreateOrder(string customer, IReadOnlyCollection<OrderLineRequest> lines,
        IDelivery delivery, IDiscount? discount = null, string region = "Default")
    {
        var order = _mediator.CreateOrder(customer, lines, delivery, discount, region);
        return order;
    }

    public void ConfirmPayment(OrderId id)
    {
        _mediator.Pay(id);
        _logger.Log(LogEvent.Info("ORDER", $"Order #{id} payment confirmed"));
    }

    public void ShipOrder(OrderId id)
    {
        _mediator.Ship(id);
        _logger.Log(LogEvent.Info("ORDER", $"Order #{id} shipped"));
    }

    public void CancelOrder(OrderId id)
    {
        _mediator.Cancel(id);
        _logger.Log(LogEvent.Info("ORDER", $"Order #{id} cancelled"));
    }

    public void DeliverOrder(OrderId id)
    {
        _mediator.Deliver(id);
        _logger.Log(LogEvent.Info("ORDER", $"Order #{id} delivered"));
    }

    public string ShowSettings() => $"logger={_logger.CurrentLogger.GetType().Name}, format={_logger.Formatter.GetType().Name}";

    public string Execute(IShopCommand command, string? input = null)
    {
        ArgumentNullException.ThrowIfNull(command);
        _logger.Log(LogEvent.Info("USER", input ?? command.GetType().Name));
        var result = command.Execute(this);
        if (command.CanUndo)
        {
            _undoHistory.Push(command);
        }
        else if (command.ChangesState)
        {
            _undoHistory.Clear();
        }

        return result;
    }

    public string Undo()
    {
        if (_undoHistory.Count == 0)
        {
            return "Нет команд для отмены.";
        }

        var command = _undoHistory.Peek();
        command.Undo(this);
        _undoHistory.Pop();
        return $"Отменена команда: {command.GetType().Name}";
    }

    public void SetLogger(string type, string? filePath = null) => _logger.SetLoggerFromString(type, filePath);
    public void SetFormat(string format) => _logger.SetFormatterFromString(format);
    public void LogError(Exception exception) => _logger.Log(LogEvent.Error("ERROR", exception.Message));

    public string ShowProducts(string warehouseName = "main") => string.Join(
        Environment.NewLine,
        _mediator.GetWarehouse(warehouseName).Select(product => product.ToString()));

    public string ShowOrders() => string.Join(Environment.NewLine,
        _orders.Orders.Select(order => $"{order.Id}: {order.Customer}, {order.Status}, {order.TotalPrice}"));

    public string ShowStatistics() => _orders.ToString();

    public void Dispose() => _logger.Dispose();
}
