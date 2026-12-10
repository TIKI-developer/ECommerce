using ECommerce.Application.DiscountContext;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed class ShopFacade
{
    private readonly ShopMediator _mediator;
    private readonly Warehouse _warehouse;
    private readonly OrderManager _orders;
    private readonly LoggingProxy _logger;

    public ShopFacade(Warehouse warehouse, OrderManager orders, ILogger? logger = null)
    {
        _warehouse = warehouse;
        _orders = orders;
        _mediator = new ShopMediator(warehouse, orders);
        _logger = logger as LoggingProxy ?? new LoggingProxy(logger);
        LoggingFacade.Logger = _logger;
    }

    public Warehouse Warehouse => _warehouse;
    public OrderManager Orders => _orders;
    public ShopMediator Mediator => _mediator;
    public ILogger Logger => _logger;

    public void AddProduct(Product product)
    {
        _warehouse.AddProduct(product);
    }

    public void RemoveProduct(ProductId id)
    {
        if (_mediator.IsReserved(id))
        {
            throw new InvalidOperationException("Нельзя удалить товар, зарезервированный активным заказом.");
        }

        _warehouse.RemoveById(id);
    }

    public void ChangePrice(ProductId id, Price price)
    {
        var product = _warehouse.FindById(id);
        var oldPrice = product.Price;
        product.SetPrice(price);
        _logger.Log(LogEvent.Info("PRICE", $"{product.Name}: {oldPrice} -> {product.Price}"));
    }

    public void ChangeQuantity(ProductId id, int delta)
    {
        var product = _warehouse.FindById(id);
        if (delta > 0)
        {
            product.Quantity.Increment(delta);
        }
        else if (delta < 0)
        {
            product.Quantity.Decrement(Math.Abs(delta));
        }
        _logger.Log(LogEvent.Info("WAREHOUSE", $"Product {product.Name} quantity changed by {delta}, stock={product.Quantity.Value}"));
    }

    public void Transfer(ProductId id, Warehouse target)
    {
        _warehouse.TransferTo(id, target);
    }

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
        return command.Execute(this);
    }

    public void SetLogger(string type, string? filePath = null) => _logger.SetLoggerFromString(type, filePath);
    public void SetFormat(string format) => _logger.SetFormatterFromString(format);
    public void LogError(Exception exception) => _logger.Log(LogEvent.Error("ERROR", exception.Message));

    public string ShowProducts() => string.Join(Environment.NewLine, _warehouse.Select(product => product.ToString()));

    public string ShowOrders() => string.Join(Environment.NewLine,
        _orders.Orders.Select(order => $"{order.Id}: {order.Customer}, {order.Status}, {order.TotalPrice}"));

    public string ShowStatistics() => _orders.ToString();
}
