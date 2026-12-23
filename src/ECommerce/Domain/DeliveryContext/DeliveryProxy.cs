using ECommerce.Domain.OrderContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.DeliveryContext;

public class DeliveryProxy : IDelivery
{
    private readonly Dictionary<DeliveryCacheKey, Price> _costCache = [];
    private readonly Dictionary<DeliveryCacheKey, bool> _availabilityCache = [];
    private IDelivery _realDelivery;

    public IDeliveryRequestLog RequestLog { get; }

    public DeliveryProxy(IDelivery realDelivery, IDeliveryRequestLog? requestLog = null)
    {
        ArgumentNullException.ThrowIfNull(realDelivery);
        _realDelivery = realDelivery;
        RequestLog = requestLog ?? new InMemoryDeliveryRequestLog();
    }

    public IDelivery RealDelivery
    {
        get => _realDelivery;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _realDelivery = value;
            Invalidate();
        }
    }

    /// <summary>Сбрасывает кеш, когда условия доставки могли измениться.</summary>
    public void Invalidate()
    {
        _costCache.Clear();
        _availabilityCache.Clear();
    }

    public string Region => RealDelivery.Region;

    public Price GetCost(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var key = CreateCacheKey(order);

        if (!IsAvailable(order))
        {
            var reason = string.Equals(RealDelivery.Region, order.Region, StringComparison.OrdinalIgnoreCase)
                ? "The delivery strategy rejected the order, for example because of its weight."
                : $"Delivery serves region '{RealDelivery.Region}', not '{order.Region}'.";
            RecordRequest(order, DeliveryRequestOutcome.Unavailable, null, reason);
            throw new DeliveryUnavailableException(order.Id, RealDelivery.GetType().Name, reason);
        }

        if (_costCache.TryGetValue(key, out var cachedCost))
        {
            RecordRequest(order, DeliveryRequestOutcome.CacheHit, cachedCost, null);
            return cachedCost;
        }

        var cost = RealDelivery.GetCost(order);
        RemoveStaleEntries(_costCache, key);
        _costCache[key] = cost;
        RecordRequest(order, DeliveryRequestOutcome.Calculated, cost, null);

        return cost;
    }

    public Interval<DateTime> GetEstimatedTime()
    {
        return RealDelivery.GetEstimatedTime();
    }

    public bool IsAvailable(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (!string.Equals(RealDelivery.Region, order.Region, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var key = CreateCacheKey(order);

        if (_availabilityCache.TryGetValue(key, out var cachedAvailability))
        {
            return cachedAvailability;
        }

        var result = RealDelivery.IsAvailable(order);
        RemoveStaleEntries(_availabilityCache, key);
        _availabilityCache[key] = result;

        return result;
    }

    public string ToString(Order order) =>
        $"{RealDelivery.GetType().Name} (region: {RealDelivery.Region})" +
        $"\nCost: {GetCost(order)}" +
        $"\nEstimatedTime: {GetEstimatedTime()}" +
        $"\nIsAvailable: {IsAvailable(order)}";

    private void RecordRequest(
        Order order,
        DeliveryRequestOutcome outcome,
        Price? cost,
        string? reason) => RequestLog.Record(new DeliveryRequestLogEntry(
            order.Id,
            RealDelivery.GetType().Name,
            outcome,
            order.TotalWeight.Kilograms,
            order.Region,
            cost,
            reason,
            DateTimeOffset.UtcNow));

    private DeliveryCacheKey CreateCacheKey(Order order) => new(
        order.Id,
        RealDelivery.GetType(),
        RealDelivery.Region.ToUpperInvariant(),
        order.TotalWeight.Kilograms,
        order.ProductsPrice.Value,
        string.Join('|', order.Items.Select(item =>
            $"{item.Id.Value}:{item.Quantity.Value}:{item.TotalPrice.Value}:{item.Weight.Kilograms}:kg")));

    private static void RemoveStaleEntries<TValue>(
        Dictionary<DeliveryCacheKey, TValue> cache,
        DeliveryCacheKey currentKey)
    {
        foreach (var key in cache.Keys
                     .Where(key => key.OrderId == currentKey.OrderId && key != currentKey)
                     .ToArray())
        {
            cache.Remove(key);
        }
    }

    private readonly record struct DeliveryCacheKey
        (OrderId OrderId,
        Type DeliveryType,
        string Region,
        decimal WeightKilograms,
        decimal ProductsPrice,
        string ItemsSignature);
}
