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
