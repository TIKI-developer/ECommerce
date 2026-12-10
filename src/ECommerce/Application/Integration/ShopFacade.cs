using ECommerce.Application.DiscountContext;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed class ShopFacade
{
    private readonly ShopMediator _mediator;
    private readonly Warehouse _warehouse;
    private readonly OrderManager _orders;

    public ShopFacade(Warehouse warehouse, OrderManager orders)
    {
        _warehouse = warehouse;
        _orders = orders;
        _mediator = new ShopMediator(warehouse, orders);
    }

    public Warehouse Warehouse => _warehouse;
    public OrderManager Orders => _orders;
    public ShopMediator Mediator => _mediator;

    public void AddProduct(Product product) => _warehouse.AddProduct(product);

    public void RemoveProduct(ProductId id)
    {
        if (_mediator.IsReserved(id))
        {
            throw new InvalidOperationException("Нельзя удалить товар, зарезервированный активным заказом.");
        }

        _warehouse.RemoveById(id);
    }

    public void ChangePrice(ProductId id, Price price) => _warehouse.FindById(id).SetPrice(price);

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
    }

    public void Transfer(ProductId id, Warehouse target) => _warehouse.TransferTo(id, target);

    public Order CreateOrder(string customer, IReadOnlyCollection<OrderLineRequest> lines,
        IDelivery delivery, IDiscount? discount = null, string region = "Default") =>
        _mediator.CreateOrder(customer, lines, delivery, discount, region);

    public void ConfirmPayment(OrderId id) => _mediator.Pay(id);
    public void ShipOrder(OrderId id) => _mediator.Ship(id);
    public void CancelOrder(OrderId id) => _mediator.Cancel(id);

    public string ShowProducts() => string.Join(Environment.NewLine, _warehouse.Select(product => product.ToString()));

    public string ShowOrders() => string.Join(Environment.NewLine,
        _orders.Orders.Select(order => $"{order.Id}: {order.Customer}, {order.Status}, {order.TotalPrice}"));

    public string ShowStatistics() => _orders.ToString();
}
