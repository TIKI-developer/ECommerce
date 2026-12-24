using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.OrderContext.Events;

namespace ECommerce.Domain.OrderContext;

public class OrderManager : IObserverCustom<OrderStatusChanged>
{
    private readonly List<Order> _orders = [];
    private readonly HashSet<string> _customers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, decimal> _bonuses = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<OrderId, OrderStatus> _lastStatuses = [];
    private readonly Dictionary<OrderId, decimal> _paidAmounts = [];
    private readonly Dictionary<OrderId, decimal> _paidCashbacks = [];
    private readonly int _maxActiveOrders;
    private decimal _turnover;
    private int _activeOrderCount;
    private ILogger? _logger;

    public decimal Turnover => _turnover;
    public int ActiveOrderCount => _activeOrderCount;
    public int CustomerCount => _customers.Count;
    public int MaxActiveOrders => _maxActiveOrders;
    public IReadOnlyCollection<Order> Orders => _orders.ToList().AsReadOnly();
    internal IReadOnlyDictionary<string, decimal> BonusBalances =>
        new Dictionary<string, decimal>(_bonuses, StringComparer.OrdinalIgnoreCase);
    internal IReadOnlyDictionary<OrderId, decimal> PaidAmounts => new Dictionary<OrderId, decimal>(_paidAmounts);
    internal IReadOnlyDictionary<OrderId, decimal> PaidCashbacks => new Dictionary<OrderId, decimal>(_paidCashbacks);

    public OrderManager(int maxActiveOrders = 10)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxActiveOrders);
        _maxActiveOrders = maxActiveOrders;
    }

    public static OrderManager Create(int maxActiveOrders = 10)
        => new(maxActiveOrders);

    public decimal GetBonus(string customer) => _bonuses.GetValueOrDefault(customer);

    /// <summary>Подключает журнал изменений заказов.</summary>
    public void AttachLogger(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    internal void RestoreState(
        IEnumerable<Order> orders,
        decimal turnover,
        IReadOnlyDictionary<string, decimal> customerBonuses,
        IReadOnlyDictionary<int, decimal> paidAmounts,
        IReadOnlyDictionary<int, decimal> paidCashbacks)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(customerBonuses);
        ArgumentNullException.ThrowIfNull(paidAmounts);
        ArgumentNullException.ThrowIfNull(paidCashbacks);

        if (turnover < 0)
        {
            throw new ArgumentException("Оборот магазина не может быть отрицательным.", nameof(turnover));
        }

        var restoredOrders = orders.ToList();
        if (restoredOrders.Any(order => order is null) ||
            restoredOrders.Select(order => order.Id).Distinct().Count() != restoredOrders.Count)
        {
            throw new ArgumentException("Список заказов содержит пустые или повторяющиеся записи.", nameof(orders));
        }

        var activeCount = restoredOrders.Count(order =>
            order.Status is OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Shipped);
        if (activeCount > _maxActiveOrders)
        {
            throw new ArgumentException("Количество активных заказов превышает сохранённый лимит.", nameof(orders));
        }

        foreach (var (customer, amount) in customerBonuses)
        {
            if (string.IsNullOrWhiteSpace(customer) || amount < 0)
            {
                throw new ArgumentException("Снимок содержит некорректный баланс клиента.", nameof(customerBonuses));
            }
        }

        if (!paidAmounts.Keys.Order().SequenceEqual(paidCashbacks.Keys.Order()) ||
            paidAmounts.Any(pair => pair.Value < 0) || paidCashbacks.Any(pair => pair.Value < 0))
        {
            throw new ArgumentException("Финансовые данные заказов повреждены.");
        }

        var ordersById = restoredOrders.ToDictionary(order => order.Id.Value);
        foreach (var orderId in paidAmounts.Keys)
        {
            if (!ordersById.TryGetValue(orderId, out var order) ||
                order.Status is not (OrderStatus.Paid or OrderStatus.Shipped))
            {
                throw new ArgumentException("Оплата связана с отсутствующим или неоплаченным заказом.", nameof(paidAmounts));
            }
        }

        _orders.Clear();
        _customers.Clear();
        _bonuses.Clear();
        _lastStatuses.Clear();
        _paidAmounts.Clear();
        _paidCashbacks.Clear();

        foreach (var order in restoredOrders)
        {
            order.Subscribe(this);
            _orders.Add(order);
            _lastStatuses.Add(order.Id, order.Status);
            _customers.Add(order.Customer);
        }

        foreach (var pair in customerBonuses)
        {
            _bonuses.Add(pair.Key, pair.Value);
        }

        foreach (var pair in paidAmounts)
        {
            _paidAmounts.Add(OrderId.FromValue(pair.Key), pair.Value);
        }

        foreach (var pair in paidCashbacks)
        {
            _paidCashbacks.Add(OrderId.FromValue(pair.Key), pair.Value);
        }

        _activeOrderCount = activeCount;
        _turnover = turnover;
    }

    public void OnEvent(OrderStatusChanged orderStatusChangedEvent)
    {
        var order = GetOrderById(orderStatusChangedEvent.Id);

        if (order.Status != orderStatusChangedEvent.NewStatus ||
            !_lastStatuses.TryGetValue(orderStatusChangedEvent.Id, out var currentStatus) ||
            currentStatus != orderStatusChangedEvent.OldStatus)
        {
            return;
        }

        _lastStatuses[orderStatusChangedEvent.Id] = orderStatusChangedEvent.NewStatus;
        LogStatus(order, orderStatusChangedEvent);

        switch (orderStatusChangedEvent.NewStatus)
        {
            case OrderStatus.Delivered:
                _activeOrderCount--;
                _paidAmounts.Remove(order.Id);
                _paidCashbacks.Remove(order.Id);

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
                }

                break;

            case OrderStatus.Cancelled:
                _activeOrderCount--;

                if ((orderStatusChangedEvent.OldStatus is OrderStatus.Paid) &&
                    _paidAmounts.Remove(order.Id, out var paidAmount))
                {
                    _turnover -= paidAmount;

                    if (_paidCashbacks.Remove(order.Id, out var cashbackAmount) && cashbackAmount > 0)
                    {
                        _bonuses[order.Customer] =
                            Math.Max(0m, _bonuses.GetValueOrDefault(order.Customer) - cashbackAmount);
                    }
                }

                break;
        }
    }

    public Order CreateOrder(string customer,
                             ICollection<ProductItem> products,
                             IDelivery delivery,
                             string region = "Default",
                             IDeliveryRequestLog? requestLog = null)
    {
        var order = Order.Create(customer, products, delivery, region, requestLog);
        Register(order);

        return order;
    }

    public void Register(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (_activeOrderCount >= _maxActiveOrders)
        {
            throw new InvalidOperationException(
                $"Достигнут лимит активных заказов ({_maxActiveOrders}).");
        }

        if (order.Status != OrderStatus.Pending || _lastStatuses.ContainsKey(order.Id))
        {
            throw new InvalidOperationException("Зарегистрировать можно только новый заказ.");
        }

        order.Subscribe(this);
        _orders.Add(order);
        _lastStatuses.Add(order.Id, order.Status);
        _customers.Add(order.Customer);
        _activeOrderCount++;
        _logger?.Log(LogEvent.Info("ORDER", $"order #{order.Id} created; {order}"));
    }

    private void LogStatus(Order order, OrderStatusChanged change)
    {
        var details = change.NewStatus switch
        {
            OrderStatus.Shipped when order.Delivery is DeliveryProxy proxy =>
                $", shipped via {proxy.RealDelivery.GetType().Name}",
            OrderStatus.Cancelled => ", cancelled by user",
            _ => string.Empty
        };

        _logger?.Log(LogEvent.Info("ORDER",
            $"order #{order.Id}: status changed {change.OldStatus} -> {change.NewStatus}{details}"));
    }

    public Order GetOrderById(OrderId id) =>
        _orders.FirstOrDefault(order => order.Id == id)
        ?? throw new KeyNotFoundException($"Заказ с идентификатором {id} не найден.");

    public override string ToString() =>
        $"{GetType().Name}" +
        $"\nActiveOrderCount: {ActiveOrderCount}/{MaxActiveOrders}" +
        $"\nTurnover: {Turnover}" +
        $"\nCustomers: {CustomerCount}";
}
