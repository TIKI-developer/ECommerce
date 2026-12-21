using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Application.Persistence;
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
        internal IReadOnlyDictionary<string, decimal> BonusBalances =>
            new Dictionary<string, decimal>(_bonuses, StringComparer.OrdinalIgnoreCase);
        internal IReadOnlyDictionary<OrderId, decimal> PaidAmounts => new Dictionary<OrderId, decimal>(_paidAmounts);
        internal IReadOnlyDictionary<OrderId, decimal> PaidCashbacks => new Dictionary<OrderId, decimal>(_paidCashbacks);

        public OrderManager(int maxActiveOrders = 10, ILogger? logger = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxActiveOrders);
            _maxActiveOrders = maxActiveOrders;
            _logger = logger ?? new ConsoleLogger();
        }

        public static OrderManager Create(int maxActiveOrders = 10, ILogger? logger = null)
            => new(maxActiveOrders, logger);

        internal void RestoreOrders(IEnumerable<Order> restoredOrders)
        {
            ArgumentNullException.ThrowIfNull(restoredOrders);
            var orders = restoredOrders.ToList();
            if (orders.Any(order => order is null) ||
                orders.Select(order => order.Id).Distinct().Count() != orders.Count)
            {
                throw new ArgumentException("Заказы снимка должны быть непустыми и иметь уникальные ID.", nameof(restoredOrders));
            }

            var activeCount = orders.Count(order => order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped);
            if (activeCount > _maxActiveOrders)
            {
                throw new ArgumentException("Число активных заказов превышает сохранённый лимит.", nameof(restoredOrders));
            }

            _orders.Clear();
            _customers.Clear();
            _bonuses.Clear();
            _lastStatuses.Clear();
            _paidAmounts.Clear();
            _paidCashbacks.Clear();
            _turnover = 0;
            _activeOrderCount = 0;

            foreach (var order in orders)
            {
                order.SetLogger(_logger);
                order.Subscribe(this);
                _orders.Add(order);
                _lastStatuses.Add(order.Id, order.Status);
                _customers.Add(order.Customer);

                if (order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped)
                {
                    _activeOrderCount++;
                }
            }
        }

        internal void RestoreAccountingState(OrderAccountingData accounting)
        {
            ArgumentNullException.ThrowIfNull(accounting);
            if (accounting.Turnover < 0 || accounting.CustomerBonuses is null ||
                accounting.PaidAmounts is null || accounting.PaidCashbacks is null)
            {
                throw new ArgumentException("Сохранённые показатели заказов некорректны.", nameof(accounting));
            }

            var ordersById = _orders.ToDictionary(order => order.Id);
            var paidAmounts = new Dictionary<OrderId, decimal>();
            foreach (var (value, amount) in accounting.PaidAmounts)
            {
                var id = OrderId.FromValue(value);
                if (amount < 0 || !ordersById.TryGetValue(id, out var order) ||
                    order.Status is not (OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped))
                {
                    throw new ArgumentException("Сохранённая сумма оплаты не соответствует заказу.", nameof(accounting));
                }

                paidAmounts.Add(id, amount);
            }

            var paidCashbacks = new Dictionary<OrderId, decimal>();
            foreach (var (value, cashback) in accounting.PaidCashbacks)
            {
                var id = OrderId.FromValue(value);
                if (cashback < 0 || !paidAmounts.ContainsKey(id))
                {
                    throw new ArgumentException("Сохранённый cashback не соответствует сумме оплаты.", nameof(accounting));
                }

                paidCashbacks.Add(id, cashback);
            }

            if (!paidAmounts.Keys.ToHashSet().SetEquals(paidCashbacks.Keys) ||
                _orders.Any(order => (order.Status is OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped) &&
                    !paidAmounts.ContainsKey(order.Id)))
            {
                throw new ArgumentException("Наборы оплаченных заказов в снимке не совпадают.", nameof(accounting));
            }

            var bonuses = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var (customer, bonus) in accounting.CustomerBonuses)
            {
                if (string.IsNullOrWhiteSpace(customer) || bonus < 0 || !bonuses.TryAdd(customer, bonus))
                {
                    throw new ArgumentException("Сохранённый баланс клиента некорректен.", nameof(accounting));
                }
            }

            _turnover = accounting.Turnover;
            _bonuses.Clear();
            foreach (var (customer, bonus) in bonuses)
            {
                _bonuses.Add(customer, bonus);
            }

            _paidAmounts.Clear();
            foreach (var (id, amount) in paidAmounts)
            {
                _paidAmounts.Add(id, amount);
            }

            _paidCashbacks.Clear();
            foreach (var (id, cashback) in paidCashbacks)
            {
                _paidCashbacks.Add(id, cashback);
            }
        }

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
                    if ((@event.OldStatus is OrderStatus.Paid or OrderStatus.Packed) &&
                        _paidAmounts.Remove(order.Id, out var paidAmount))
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
