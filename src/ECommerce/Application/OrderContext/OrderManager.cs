using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;

namespace ECommerce.Application.OrderContext
{
    public class OrderManager : IObserverCustom<OrderStatusChanged>
    {
        private readonly List<Order> _orders = [];
        private readonly HashSet<string> _customers = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, decimal> _bonuses = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<OrderId, OrderStatus> _lastStatuses = [];
        private readonly Dictionary<OrderId, decimal> _paidAmounts = [];
        private readonly Dictionary<OrderId, decimal> _paidCashbacks = [];
        private readonly int _maxActiveOrders;
        private ILogger _logger;
        private decimal _turnover;
        private int _activeOrderCount;

        public decimal Turnover => _turnover;
        public int ActiveOrderCount => _activeOrderCount;
        public int CustomerCount => _customers.Count;
        public int MaxActiveOrders => _maxActiveOrders;
        public IReadOnlyCollection<Order> Orders => _orders.ToList().AsReadOnly();

        public OrderManager(int maxActiveOrders = 10, ILogger? logger = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxActiveOrders);
            _maxActiveOrders = maxActiveOrders;
            _logger = logger ?? new ConsoleLogger();
        }

        public static OrderManager Create(int maxActiveOrders = 10, ILogger? logger = null)
            => new(maxActiveOrders, logger);

        internal void SetLogger(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            _logger = logger;
            foreach (var order in _orders)
            {
                order.SetLogger(logger);
            }
        }

        public decimal GetBonus(string customer) => _bonuses.GetValueOrDefault(customer);

        public void OnEvent(OrderStatusChanged @event)
        {
            var order = GetOrderById(@event.Id);
            if (order.Status != @event.NewStatus ||
                !_lastStatuses.TryGetValue(@event.Id, out var currentStatus) ||
                currentStatus != @event.OldStatus)
            {
                return;
            }

            _lastStatuses[@event.Id] = @event.NewStatus;

            switch (@event.NewStatus)
            {
                case OrderStatus.Delivered:
                    _activeOrderCount--;
                    _paidAmounts.Remove(order.Id);
                    _paidCashbacks.Remove(order.Id);
                    Log($"Active orders: {_activeOrderCount}");
                    break;

                case OrderStatus.Paid:
                    var total = order.TotalPrice.Value;
                    var cashback = order.Cashback.Value;
                    _paidAmounts[order.Id] = total;
                    _paidCashbacks[order.Id] = cashback;
                    _turnover += total;
                    if (cashback > 0)
                    {
                        _bonuses[order.Customer] = _bonuses.GetValueOrDefault(order.Customer) + cashback;
                        Log(
                            $"  cashback +{cashback} to '{order.Customer}' " +
                            $"(balance={_bonuses[order.Customer]})");
                    }
                    Log($"Turnover: {_turnover}");
                    break;

                case OrderStatus.Cancelled:
                    _activeOrderCount--;
                    if (@event.OldStatus == OrderStatus.Paid && _paidAmounts.Remove(order.Id, out var paidAmount))
                    {
                        _turnover -= paidAmount;
                        if (_paidCashbacks.Remove(order.Id, out var cashbackAmount) && cashbackAmount > 0)
                        {
                            _bonuses[order.Customer] =
                                Math.Max(0m, _bonuses.GetValueOrDefault(order.Customer) - cashbackAmount);
                            Log(
                                $"  cashback rollback -{cashbackAmount} from '{order.Customer}' " +
                                $"(balance={_bonuses[order.Customer]})");
                        }
                    }
                    Log(
                        $"  active orders: {_activeOrderCount}, turnover: {_turnover}");
                    break;
            }

            _logger.Log(LogEvent.Info(
                "ORDER", $"Status changed {order}: {@event.OldStatus} -> {@event.NewStatus}"));
        }

        public Order CreateOrder(string customer,
                                 ICollection<ProductItem> products,
                                 IDelivery delivery,
                                 string region = "Default")
        {
            if (_activeOrderCount >= _maxActiveOrders)
            {
                Log($"CreateOrder rejected: max active orders ({_maxActiveOrders}) reached");
                throw new InvalidOperationException(
                    $"Max active orders ({_maxActiveOrders}) reached");
            }

            var order = Order.Create(customer, products, delivery, region, _logger);
            order.Subscribe(this);
            _orders.Add(order);
            _lastStatuses.Add(order.Id, order.Status);
            _customers.Add(customer);
            _activeOrderCount++;

            _logger.Log(LogEvent.Info(
                "ORDER", $"Order created (active={_activeOrderCount}, customers={_customers.Count}): {order}"));

            return order;
        }

        public Order GetOrderById(OrderId id) =>
            _orders.FirstOrDefault(order => order.Id == id)
            ?? throw new KeyNotFoundException($"Заказ с идентификатором {id} не найден.");

        public override string ToString() =>
            $"{GetType().Name}" +
            $"\nActiveOrderCount: {ActiveOrderCount}/{MaxActiveOrders}" +
            $"\nTurnover: {Turnover}" +
            $"\nCustomers: {CustomerCount}";

        private void Log(string message) => _logger.Log(LogEvent.Info("MANAGER", message));
    }
}
