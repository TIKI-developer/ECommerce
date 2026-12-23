using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Core.Interfaces;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext;

public class Order : IObservableCustom<OrderStatusChanged>
{
    private readonly List<ProductItem> _products;
    private readonly DeliveryProxy _delivery;
    private OrderStatus _orderStatus;
    private readonly List<IDiscount> _discounts;
    private readonly ICollection<IObserverCustom<OrderStatusChanged>> _observers;

    public OrderId Id { get; }
    public string Customer { get; }
    public string Region { get; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<ProductItem> Items =>
        Array.AsReadOnly(_products.Select(product => product.Clone()).ToArray());
    internal IReadOnlyList<IDiscount> Discounts => _discounts;

    public IDelivery Delivery
    {
        get => _delivery;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _delivery.RealDelivery = value;
        }
    }

    public OrderStatus Status
    {
        get => _orderStatus;
        set
        {
            if (_orderStatus == value)
            {
                return;
            }

            if (!CanChangeStatus(_orderStatus, value))
            {
                throw new InvalidOperationException(
                    $"Нельзя изменить статус заказа с {_orderStatus} на {value}.");
            }

            var previousStatus = _orderStatus;
            _orderStatus = value;
            Notify(new OrderStatusChanged
            {
                Id = Id,
                OldStatus = previousStatus,
                NewStatus = value,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    public Weight TotalWeight => Weight.FromKilograms(
        _products.Sum(p => p.Weight.Kilograms * p.Quantity.Value));

    public Price ProductsPrice => CalculateProductsPrice();

    public Price DeliveryPrice => CalculateDiscounts().DeliveryPrice;

    public Price TotalPrice => CalculateDiscounts().TotalPrice;

    public Price Cashback => CalculateDiscounts().Cashback;

    private Order(OrderId id,
                  string customer,
                  string region,
                  ICollection<ProductItem> products,
                  IDelivery delivery)
    {
        Id = id;
        Customer = customer;
        Region = region;
        _products = [.. products.Select(product => product.Clone())];
        _delivery = new DeliveryProxy(delivery);
        _orderStatus = OrderStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
        _discounts = [];
        _observers = [];
    }

    internal static Order Restore(
        OrderId id,
        string customer,
        string region,
        ICollection<ProductItem> products,
        IDelivery delivery,
        OrderStatus status,
        DateTimeOffset createdAt,
        IEnumerable<IDiscount> discounts)
    {
        ArgumentNullException.ThrowIfNull(discounts);
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        var order = new Order(id, customer, region, products, delivery)
        {
            _orderStatus = status,
            CreatedAt = createdAt
        };
        order._discounts.AddRange(discounts);
        return order;
    }

    public Order(Order other)
    {
        Id = other.Id;
        Customer = other.Customer;
        Region = other.Region;
        CreatedAt = other.CreatedAt;
        _products = [.. other._products.Select(product => product.Clone())];
        _delivery = new DeliveryProxy(other._delivery.RealDelivery);
        _orderStatus = other._orderStatus;
        _discounts = [.. other._discounts];
        _observers = [];
    }

    public Order Clone() => new(this);

    public static Order Create(string customer,
                               ICollection<ProductItem> products,
                               IDelivery delivery,
                               string region = "Default")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customer);
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentNullException.ThrowIfNull(products);
        ArgumentNullException.ThrowIfNull(delivery);

        if (products.Count == 0)
        {
            throw new ArgumentException("Заказ должен содержать хотя бы одну позицию.", nameof(products));
        }

        if (products.Any(product => product is null))
        {
            throw new ArgumentException("Заказ не может содержать пустую позицию.", nameof(products));
        }

        return new Order(OrderId.Create(), customer, region, products, delivery);
    }

    public bool RegisterDiscount(IDiscount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);

        if (_discounts.Contains(discount))
        {
            return false;
        }

        _discounts.Add(discount);
        return true;
    }

    public void AddItem(ProductItem product)
    {
        ArgumentNullException.ThrowIfNull(product);
        _products.Add(product.Clone());
    }

    public void RemoveItem(ProductItem product)
    {
        ArgumentNullException.ThrowIfNull(product);
        _products.RemoveAll(existing => existing.Id == product.Id);
    }

    public void Subscribe(IObserverCustom<OrderStatusChanged> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }
    public void Unsubscribe(IObserverCustom<OrderStatusChanged> observer) => _observers.Remove(observer);

    public void Notify(OrderStatusChanged @event)
    {
        List<Exception>? errors = null;
        foreach (var observer in _observers.ToArray())
        {
            try
            {
                observer.OnEvent(@event);
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException("Не удалось уведомить всех наблюдателей заказа.", errors);
        }
    }

    public void SetDelivery(IDelivery delivery)
    {
        Delivery = delivery;
    }

    public static Order operator +(Order order, IDiscount discount)
    {
        discount.Apply(order);
        return order;
    }

    public override string ToString() =>
        $"{GetType().Name}" +
        $"\nId: {Id}" +
        $"\nCustomer: {Customer}" +
        $"\nRegion: {Region}" +
        $"\nProducts:\n{string.Join(", ", _products.Select(e => $"[{e}]"))}" +
        $"\nStatus: {Status}" +
        $"\nDelivery:\n{_delivery.ToString(this)}" +
        $"\nTotalWeight: {TotalWeight}" +
        $"\nTotalPrice: {TotalPrice}" +
        $"\nCashback: {Cashback}";

    private static bool CanChangeStatus(OrderStatus current, OrderStatus next) =>
        (current, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Paid or OrderStatus.Cancelled) => true,
            (OrderStatus.Paid, OrderStatus.Shipped or OrderStatus.Cancelled) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            _ => false
        };

    private DiscountCalculation CalculateDiscounts()
    {
        var productsPrice = CalculateRawProductsPrice();

        return ApplyDiscountStrategies(
            new DiscountCalculation(productsPrice, _delivery.GetCost(this)));
    }

    private Price CalculateProductsPrice()
    {
        var productsPrice = CalculateRawProductsPrice();
        return ApplyDiscountStrategies(
            new DiscountCalculation(productsPrice, Price.Create(0, productsPrice.Currency)))
            .ProductsPrice;
    }

    private Price CalculateRawProductsPrice()
    {
        var currency = _products.Count == 0
            ? Currency.RUB
            : _products[0].TotalPrice.Currency;
        return _products
            .Select(item => item.TotalPrice)
            .DefaultIfEmpty(Price.Create(0, currency))
            .Aggregate((left, right) => left + right);
    }

    private DiscountCalculation ApplyDiscountStrategies(DiscountCalculation calculation)
    {
        foreach (var discount in _discounts)
        {
            calculation = discount.Apply(calculation);
        }

        return calculation;
    }
}
