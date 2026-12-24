using ECommerce.Core.Interfaces;
using ECommerce.Core.Text;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.DiscountContext.Discounts;
using ECommerce.Domain.OrderContext.Events;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.OrderContext;

public class Order : IObservableCustom<OrderStatusChanged>
{
    private readonly List<ProductItem> _products;
    private readonly DeliveryProxy _delivery;
    private OrderStatus _orderStatus;
    private readonly List<IDiscount> _discounts;
    private readonly ICollection<IObserverCustom<OrderStatusChanged>> _observers;
    private DiscountCalculation? _paidCalculation;
    private OrderPaymentSnapshot? _paymentSnapshot;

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
            EnsureEditable();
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
            if (value == OrderStatus.Paid)
            {
                _paidCalculation = CalculateDiscounts();
                _paymentSnapshot = null;
            }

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
    public Price ProductsPrice => _paymentSnapshot?.ProductsPrice ?? _paidCalculation?.ProductsPrice ?? CalculateProductsPrice();
    public Price DeliveryPrice => _paymentSnapshot?.DeliveryPrice ?? _paidCalculation?.DeliveryPrice ?? CalculateDiscounts().DeliveryPrice;
    public Price TotalPrice => _paymentSnapshot?.TotalPrice ?? _paidCalculation?.TotalPrice ?? CalculateDiscounts().TotalPrice;
    public Price Cashback => _paymentSnapshot?.Cashback ?? _paidCalculation?.Cashback ?? CalculateDiscounts().Cashback;

    internal OrderPaymentSnapshot? PaymentSnapshot => _paymentSnapshot ?? (_paidCalculation is { } calculation
        ? new OrderPaymentSnapshot(
            calculation.ProductsPrice,
            calculation.DeliveryPrice,
            calculation.TotalPrice,
            calculation.Cashback)
        : null);

    private Order(OrderId id,
                  string customer,
                  string region,
                  ICollection<ProductItem> products,
                  IDelivery delivery,
                  IDeliveryRequestLog? requestLog = null)
    {
        Id = id;
        Customer = customer;
        Region = region;
        _products = [.. products.Select(product => product.Clone())];
        _delivery = new DeliveryProxy(delivery, requestLog);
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
        IEnumerable<IDiscount> discounts,
        OrderPaymentSnapshot? paymentSnapshot = null)
    {
        ArgumentNullException.ThrowIfNull(discounts);
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        var order = new Order(id, customer, region, products, delivery)
        {
            _orderStatus = status,
            CreatedAt = createdAt,
            _paymentSnapshot = paymentSnapshot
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
        _delivery = new DeliveryProxy(other._delivery.RealDelivery, other._delivery.RequestLog);
        _orderStatus = other._orderStatus;
        _paidCalculation = other._paidCalculation;
        _paymentSnapshot = other._paymentSnapshot;
        _discounts = [.. other._discounts];
        _observers = [];
    }

    public Order Clone() => new(this);

    public static Order Create(string customer,
                               ICollection<ProductItem> products,
                               IDelivery delivery,
                               string region = "Default",
                               IDeliveryRequestLog? requestLog = null)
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

        return new Order(OrderId.Create(), customer, region, products, delivery, requestLog);
    }

    public void AddItem(ProductItem product)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureEditable();
        _products.Add(product.Clone());
    }

    public void RemoveItem(ProductItem product)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureEditable();
        _products.RemoveAll(existing => existing.Id == product.Id);
    }

    public void SetDelivery(IDelivery delivery)
    {
        Delivery = delivery;
    }

    public bool RegisterDiscount(IDiscount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);
        EnsureEditable();

        if (_discounts.Contains(discount))
            return false;

        if (discount is GiftDiscount giftDiscount)
        {
            AddItem(giftDiscount.Gift);
        }

        _discounts.Add(discount);

        return true;
    }

    public bool RemoveDiscount(IDiscount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);
        EnsureEditable();

        if (!_discounts.Contains(discount))
        {
            return false;
        }

        if (discount is GiftDiscount giftDiscount)
        {
            _products.RemoveAll(item =>
                item.Id == giftDiscount.GiftId);
        }

        return _discounts.Remove(discount);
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

    public void ApplyDiscount(IDiscount discount)
    {
        RegisterDiscount(discount);
    }

    public static Order operator +(Order order, IDiscount discount)
    {
        order.ApplyDiscount(discount);

        return order;
    }

    // Стоимость доставки не запрашивается: ToString не должен обращаться к службе и бросать исключения.
    public override string ToString() => EntityText.Format("Order",
        ("id", Id), ("customer", Customer), ("status", Status), ("items", _products.Count),
        ("productsPrice", ProductsPrice.Value));

    public static OrderSnapshot Parse(string text) => TryParse(text, out var snapshot)
        ? snapshot!
        : throw new FormatException("Неверное строковое представление Order.");

    public static bool TryParse(string? text, out OrderSnapshot? snapshot)
    {
        snapshot = null;
        if (!EntityText.TryRead(text, "Order", out var fields)
            || !int.TryParse(fields.GetValueOrDefault("id"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id)
            || !fields.TryGetValue("customer", out var customer)
            || !fields.TryGetValue("status", out var status)
            || !int.TryParse(fields.GetValueOrDefault("items"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var items)
            || !decimal.TryParse(fields.GetValueOrDefault("productsPrice"), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var price))
        {
            return false;
        }

        snapshot = new OrderSnapshot(id, customer, status, items, price);
        return true;
    }

    private static bool CanChangeStatus(OrderStatus current, OrderStatus next) =>
        (current, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Paid or OrderStatus.Cancelled) => true,
            (OrderStatus.Paid, OrderStatus.Shipped or OrderStatus.Cancelled) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered) => true,
            _ => false
        };

    private void EnsureEditable()
    {
        if (_orderStatus != OrderStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Заказ нельзя изменять в статусе {_orderStatus}; редактирование разрешено только в Pending.");
        }
    }

    private DiscountCalculation CalculateDiscounts()
    {
        var productsPrice = CalculateRawProductsPrice();

        return ApplyDiscounts(new DiscountCalculation(productsPrice, _delivery.GetCost(this)));
    }

    private Price CalculateProductsPrice()
    {
        var productsPrice = CalculateRawProductsPrice();

        return ApplyDiscounts(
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

    private DiscountCalculation ApplyDiscounts(DiscountCalculation calculation)
    {
        foreach (var discount in _discounts)
        {
            calculation = discount.Apply(this, calculation);
        }

        return calculation;
    }
}
