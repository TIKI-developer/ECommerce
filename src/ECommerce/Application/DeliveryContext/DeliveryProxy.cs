using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext;

public class DeliveryProxy : IDelivery
{
    private readonly Dictionary<DeliveryCacheKey, Price> _costCache = [];
    private readonly Dictionary<DeliveryCacheKey, bool> _availabilityCache = [];
    private IDelivery _realDelivery;

    public DeliveryProxy(IDelivery realDelivery)
    {
        ArgumentNullException.ThrowIfNull(realDelivery);
        _realDelivery = realDelivery;
    }

    public IDelivery RealDelivery
    {
        get => _realDelivery;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _realDelivery = value;
            _costCache.Clear();
            _availabilityCache.Clear();
        }
    }

    public string Region => RealDelivery.Region;

    public Price GetCost(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var key = CreateCacheKey(order);

        if (_costCache.TryGetValue(key, out var cachedCost))
        {
            return cachedCost;
        }

        var cost = RealDelivery.GetCost(order);
        RemoveStaleEntries(_costCache, key);
        _costCache[key] = cost;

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

    private readonly record struct DeliveryCacheKey(
        OrderId OrderId,
        Type DeliveryType,
        string Region,
        decimal WeightKilograms,
        decimal ProductsPrice,
        string ItemsSignature);
}
