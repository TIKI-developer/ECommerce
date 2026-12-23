using System.Text;
using ECommerce.Application.Integration;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Application;

/// <summary>Фасад: единый прикладной вход. Правил торговли не содержит, только делегирует.</summary>
public sealed class ShopFacade
{
    private readonly WarehouseRegistry _warehouses;
    private readonly OrderManager _orders;
    private readonly ShopMediator _mediator;

    public ShopFacade(Warehouse warehouse, OrderManager orders)
    {
        ArgumentNullException.ThrowIfNull(orders);
        _warehouses = new WarehouseRegistry(warehouse);
        _orders = orders;
        _mediator = new ShopMediator(_warehouses, orders);
    }

    public Warehouse Warehouse => _warehouses.Main;
    public OrderManager Orders => _orders;

    public string Execute(IShopCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return command.Execute(this);
    }

    public void AddWarehouse(string name, int capacity) => _warehouses.Add(name, capacity);

    public void AddProduct(Product product) => _mediator.AddProduct(product);

    public void RemoveProduct(ProductId id) => _mediator.RemoveProduct(id);

    public void TransferProduct(ProductId id, string targetWarehouse) =>
        _mediator.TransferProduct(id, targetWarehouse);

    public void ChangePrice(ProductId id, Price price) => _mediator.ChangePrice(id, price);

    public void ChangeQuantity(ProductId id, int delta) => _mediator.ChangeQuantity(id, delta);

    public Order CreateOrder(string customer,
                             IReadOnlyCollection<OrderLineRequest> lines,
                             IDelivery delivery,
                             IReadOnlyCollection<IDiscount> discounts,
                             string region = "Default") =>
        _mediator.CreateOrder(customer, lines, delivery, discounts, region);

    public bool ConfirmPayment(OrderId id) => _mediator.Pay(id);

    public bool ShipOrder(OrderId id) => _mediator.Ship(id);

    public bool DeliverOrder(OrderId id) => _mediator.Deliver(id);

    public bool CancelOrder(OrderId id) => _mediator.Cancel(id);

    public string ShowProducts(string warehouseName = WarehouseRegistry.MainName)
    {
        // Обход склада через его итератор (IEnumerable<Product>).
        var lines = _warehouses.Get(warehouseName).Select(product =>
            $"{product.Id}: {product.GetType().Name} \"{product.Name}\", цена {product.Price}, " +
            $"доступно {product.Quantity}, вес {product.Weight}");

        return JoinOrDefault(lines, $"На складе '{warehouseName}' нет товаров.");
    }

    public string ShowOrders() => JoinOrDefault(_orders.Orders.Select(Describe), "Заказов нет.");

    public string ShowStatistics() =>
        $"Активные заказы (не доставлены и не отменены): {_orders.ActiveOrderCount}\n" +
        $"Оборот, RUB (оплаты за вычетом возвратов): {_orders.Turnover}\n" +
        $"Уникальные клиенты: {_orders.CustomerCount}";

    public string ShowSettings() =>
        "Валюта: RUB, масса: кг\n" +
        $"Лимит активных заказов: {_orders.MaxActiveOrders}\n" +
        $"Склады: {string.Join(", ", _warehouses.Names)}";

    private static string Describe(Order order)
    {
        var text = new StringBuilder()
            .Append($"Заказ {order.Id}: {order.Customer}, {order.Status}, итого {order.TotalPrice}")
            .Append($" (доставка {order.DeliveryPrice}, кэшбэк {order.Cashback})");

        if (order.Delivery is DeliveryProxy proxy)
        {
            text.Append($", {proxy.RealDelivery.GetType().Name}, регион {order.Region}");
        }

        foreach (var item in order.Items)
        {
            text.Append($"\n  товар {item.Id}: {item.Quantity} шт. по {item.PriceAtOrder}");
        }

        return text.ToString();
    }

    private static string JoinOrDefault(IEnumerable<string> lines, string empty)
    {
        var text = string.Join(Environment.NewLine, lines);
        return text.Length == 0 ? empty : text;
    }
}
