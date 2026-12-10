using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext
{
    public class Order :
        IObservableCustom<OrderStatusChanged>
    {
        private readonly OrderId _id;
        private readonly string _customer;
        private readonly string _region;
        private readonly List<ProductItem> _products;
        private readonly DeliveryProxy _delivery;
        private OrderStatus _orderStatus;
        private readonly ICollection<IDiscount> _discounts;
        private readonly ICollection<IObserverCustom<OrderStatusChanged>> _observers;

        public OrderId Id => _id;
        public string Customer => _customer;
        public string Region => _region;
        public IReadOnlyCollection<ProductItem> Items => _products;

        public IDelivery Delivery
        {
            get => _delivery;
            set
            {
                _delivery.RealDelivery = value;
                LoggingFacade.Order($"Order {Id}: delivery -> {value.GetType().Name} (region {value.Region})");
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

                LoggingFacade.Order($"Order {Id}: status {_orderStatus} -> {value}");
                Notify(new OrderStatusChanged
                {
                    Id = Id,
                    OldStatus = _orderStatus,
                    NewStatus = value,
                    CreatedAt = DateTime.UtcNow
                });
                _orderStatus = value;
            }
        }

        public Weight TotalWeight => Weight.Create(
            _products.Sum(p =>
                Weight.CreateWithNewMeasure(p.Weight, WeightMeasure.Kilogram).Value
                * p.Quantity.Value),
            WeightMeasure.Kilogram);

        public Price ProductsPrice
        {
            get
            {
                var raw = Items
                    .Select(item => item.TotalPrice)
                    .DefaultIfEmpty(Price.Create(0))
                    .Aggregate((left, right) => left + right);
                var percent = _discounts.OfType<PercentDiscount>().Sum(d => d.Percentage);
                var multiplier = Math.Clamp(1m - (decimal)percent / 100m, 0m, 1m);
                return raw * multiplier;
            }
        }

        public Price DeliveryPrice
        {
            get
            {
                var deliveryPrice = Delivery.GetCost(this);

                return _discounts.OfType<FreeDeliveryDiscount>().Any()
                    ? Price.Create(0, deliveryPrice.Currency)
                    : deliveryPrice;
            }
        }

        public Price TotalPrice => ProductsPrice + DeliveryPrice;

        public bool HasCashback => _discounts.OfType<CashbackDiscount>().Any();

        public Price Cashback => TotalPrice *
            ((decimal)_discounts.OfType<CashbackDiscount>()
                .Sum(d => d.Percentage) / 100m);

        private Order(OrderId id, string customer, string region,
                      ICollection<ProductItem> products, IDelivery delivery)
        {
            _id = id;
            _customer = customer;
            _region = region;
            _products = [.. products];
            _delivery = new DeliveryProxy(delivery);
            _orderStatus = OrderStatus.Pending;
            _discounts = [];
            _observers = [];
        }

        public Order(Order other)
        {
            _id = other._id;
            _customer = other._customer;
            _region = other._region;
            _products = [.. other._products];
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
            => new(OrderId.Create(), customer, region, products, delivery);

        public void RegisterDiscount(IDiscount discount)
        {
            _discounts.Add(discount);
            LoggingFacade.Discount($"Order {Id}: registered {discount.GetType().Name}");
        }

        public void AddItem(ProductItem product)
        {
            _products.Add(product);
            LoggingFacade.Order($"Order {Id}: AddItem {product.Id} (qty {product.Quantity.Value})");
        }

        public void RemoveItem(ProductItem product)
        {
            _products.Remove(product);
            LoggingFacade.Order($"Order {Id}: RemoveItem {product.Id}");
        }

        public void Subscribe(IObserverCustom<OrderStatusChanged> observer) => _observers.Add(observer);
        public void Unsubscribe(IObserverCustom<OrderStatusChanged> observer) => _observers.Remove(observer);

        public void Notify(OrderStatusChanged @event)
        {
            foreach (var observer in _observers)
                observer.OnEvent(@event);
        }

        public void SetDelivery(IDelivery delivery)
        {
            _delivery.RealDelivery = delivery;
        }

        public static Order operator +(Order order, IDiscount discount)
        {
            LoggingFacade.Discount($"Order {order.Id} + {discount.GetType().Name}");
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
                (OrderStatus.Shipped, OrderStatus.Delivered or OrderStatus.Cancelled) => true,
                _ => false
            };
    }
}
