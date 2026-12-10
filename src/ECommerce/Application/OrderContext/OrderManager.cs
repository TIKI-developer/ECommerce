using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;

namespace ECommerce.Application.OrderContext
{
    public class OrderManager : IObserverCustom<OrderStatusChanged>
    {
        private readonly ICollection<Order> _orders = [];
        private readonly HashSet<string> _customers = [];
        private readonly Dictionary<string, decimal> _bonuses = [];
        private readonly int _maxActiveOrders;
        private decimal _turnover;
        private int _activeOrderCount;

        public decimal Turnover => _turnover;
        public int ActiveOrderCount => _activeOrderCount;
        public int CustomerCount => _customers.Count;
        public int MaxActiveOrders => _maxActiveOrders;
        public IReadOnlyCollection<Order> Orders => _orders.ToList().AsReadOnly();

        public OrderManager(int maxActiveOrders = 10) => _maxActiveOrders = maxActiveOrders;

        public static OrderManager Create(int maxActiveOrders = 10)
            => new(maxActiveOrders);

        public decimal GetBonus(string customer) => _bonuses.GetValueOrDefault(customer);

        public void OnEvent(OrderStatusChanged @event)
        {
            var order = _orders.FirstOrDefault(o => o.Id == @event.Id)
                ?? throw new Exception("Order doesn't exist");

            LoggingFacade.Manager(
                $"OnEvent order {order.Id}: {@event.OldStatus} -> {@event.NewStatus}");
            LoggingFacade.Logger.Log(LogEvent.Info(
                "ORDER", $"Order #{order.Id}: status changed from {@event.OldStatus} to {@event.NewStatus}"));

            switch (@event.NewStatus)
            {
                case OrderStatus.Delivered:
                    _activeOrderCount--;
                    LoggingFacade.Manager($"  active orders: {_activeOrderCount}");
                    break;

                case OrderStatus.Paid:
                    _turnover += order.TotalPrice.Value;
                    if (order.HasCashback)
                    {
                        var bonus = order.Cashback.Value;
                        _bonuses[order.Customer] =
                            _bonuses.GetValueOrDefault(order.Customer) + bonus;
                        LoggingFacade.Manager(
                            $"  cashback +{bonus} to '{order.Customer}' " +
                            $"(balance={_bonuses[order.Customer]})");
                    }
                    LoggingFacade.Manager($"  turnover: {_turnover}");
                    break;

                case OrderStatus.Cancelled:
                    _activeOrderCount--;
                    if (@event.OldStatus is OrderStatus.Paid or OrderStatus.Shipped)
                    {
                        _turnover -= order.TotalPrice.Value;
                        if (order.HasCashback)
                        {
                            var bonus = order.Cashback.Value;
                            _bonuses[order.Customer] =
                                Math.Max(0m, _bonuses.GetValueOrDefault(order.Customer) - bonus);
                            LoggingFacade.Manager(
                                $"  cashback rollback -{bonus} from '{order.Customer}' " +
                                $"(balance={_bonuses[order.Customer]})");
                        }
                    }
                    LoggingFacade.Manager(
                        $"  active orders: {_activeOrderCount}, turnover: {_turnover}");
                    break;
            }
        }

        public Order CreateOrder(string customer,
                                 ICollection<ProductItem> products,
                                 IDelivery delivery,
                                 string region = "Default")
        {
            if (_activeOrderCount >= _maxActiveOrders)
            {
                LoggingFacade.Manager(
                    $"CreateOrder rejected: max active orders ({_maxActiveOrders}) reached");
                throw new InvalidOperationException(
                    $"Max active orders ({_maxActiveOrders}) reached");
            }

            var order = Order.Create(customer, products, delivery, region);
            order.Subscribe(this);
            _orders.Add(order);
            _customers.Add(customer);
            _activeOrderCount++;

            LoggingFacade.Manager(
                $"CreateOrder {order.Id} for '{customer}' region='{region}' " +
                $"(active={_activeOrderCount}, total customers={_customers.Count})");
            LoggingFacade.Logger.Log(LogEvent.Info(
                "ORDER", $"Order #{order.Id} created, status={order.Status}"));

            return order;
        }

        public Order GetOrderById(OrderId id)
            => _orders.First(o => o.Id == id);

        public override string ToString() =>
            $"{GetType().Name}" +
            $"\nActiveOrderCount: {ActiveOrderCount}/{MaxActiveOrders}" +
            $"\nTurnover: {Turnover}" +
            $"\nCustomers: {CustomerCount}";
    }
}
