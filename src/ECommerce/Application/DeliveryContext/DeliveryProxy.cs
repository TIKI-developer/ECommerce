using ECommerce.Application.OrderContext;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
    public class DeliveryProxy : IDelivery
    {
        private readonly Dictionary<DeliveryCacheKey, Price> _costCache = [];
        private readonly Dictionary<DeliveryCacheKey, bool> _availabilityCache = [];
        private IDelivery _realDelivery;
        private ILogger _logger;

        public DeliveryProxy(IDelivery realDelivery, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(realDelivery);
            _realDelivery = realDelivery;
            _logger = logger ?? new ConsoleLogger();
        }

        internal void SetLogger(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            _logger = logger;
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
                Log($"DeliveryProxy.GetCost cache hit(order={order.Id})");
                return cachedCost;
            }

            Log($"DeliveryProxy.GetCost(order={order.Id}) -> {RealDelivery.GetType().Name}");
            var cost = RealDelivery.GetCost(order);
            RemoveStaleEntries(_costCache, key);
            _costCache[key] = cost;
            return cost;
        }

        public Interval<DateTime> GetEstimatedTime()
        {
            Log($"DeliveryProxy.GetEstimatedTime -> {RealDelivery.GetType().Name}");
            return RealDelivery.GetEstimatedTime();
        }

        public bool IsAvailable(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);
            if (!string.Equals(RealDelivery.Region, order.Region, StringComparison.OrdinalIgnoreCase))
            {
                Log(
                    $"DeliveryProxy.IsAvailable: region mismatch " +
                    $"'{RealDelivery.Region}' vs order '{order.Region}' -> false");
                return false;
            }

            var key = CreateCacheKey(order);

            if (_availabilityCache.TryGetValue(key, out var cachedAvailability))
            {
                Log($"DeliveryProxy.IsAvailable cache hit(order={order.Id})");
                return cachedAvailability;
            }

            var result = RealDelivery.IsAvailable(order);
            RemoveStaleEntries(_availabilityCache, key);
            _availabilityCache[key] = result;
            Log(
                $"DeliveryProxy.IsAvailable(order={order.Id}, {RealDelivery.GetType().Name}) -> {result}");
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
            order.TotalWeight.Value,
            order.ProductsPrice.Value,
            string.Join('|', order.Items.Select(item =>
                $"{item.Id.Value}:{item.Quantity.Value}:{item.TotalPrice.Value}:{item.Weight.Value}:{item.Weight.Measure}")));

        private void Log(string message) => _logger.Log(LogEvent.Info("DELIVERY", message));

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
}
