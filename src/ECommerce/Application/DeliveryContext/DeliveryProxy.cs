using ECommerce.Application.OrderContext;
using ECommerce.Core.Logging;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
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
            var key = CreateCacheKey(order);

            if (_costCache.TryGetValue(key, out var cachedCost))
            {
                LoggingFacade.Delivery($"DeliveryProxy.GetCost cache hit(order={order.Id})");
                return cachedCost;
            }

            LoggingFacade.Delivery($"DeliveryProxy.GetCost(order={order.Id}) -> {RealDelivery.GetType().Name}");
            var cost = RealDelivery.GetCost(order);
            _costCache[key] = cost;
            return cost;
        }

        public Interval<DateTime> GetEstimatedTime()
            => RealDelivery.GetEstimatedTime();

        public bool IsAvailable(Order order)
        {
            if (!string.Equals(RealDelivery.Region, order.Region, StringComparison.OrdinalIgnoreCase))
            {
                LoggingFacade.Delivery(
                    $"DeliveryProxy.IsAvailable: region mismatch " +
                    $"'{RealDelivery.Region}' vs order '{order.Region}' -> false");
                return false;
            }

            var key = CreateCacheKey(order);

            if (_availabilityCache.TryGetValue(key, out var cachedAvailability))
            {
                LoggingFacade.Delivery($"DeliveryProxy.IsAvailable cache hit(order={order.Id})");
                return cachedAvailability;
            }

            var result = RealDelivery.IsAvailable(order);
            _availabilityCache[key] = result;
            LoggingFacade.Delivery(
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
            RealDelivery.Region,
            order.TotalWeight.Value);

        private readonly record struct DeliveryCacheKey(
            OrderId OrderId,
            Type DeliveryType,
            string Region,
            decimal WeightKilograms);
    }
}
