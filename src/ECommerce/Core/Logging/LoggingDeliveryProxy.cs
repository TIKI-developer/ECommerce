using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Core.Interfaces;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Core.Logging
{
    public sealed class LoggingDeliveryProxy : IDelivery
    {
        private readonly IDelivery _inner;
        private readonly ILogger _logger;

        public LoggingDeliveryProxy(IDelivery inner, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(inner);
            _inner = inner;
            _logger = logger ?? new ConsoleLogger();
        }

        public string Region => _inner.Region;

        public Price GetCost(Order order)
        {
            Log($"--> {_inner.GetType().Name}.GetCost(order={order.Id})");
            var result = _inner.GetCost(order);
            Log($"<-- {_inner.GetType().Name}.GetCost = {result}");
            return result;
        }

        public Interval<DateTime> GetEstimatedTime()
        {
            Log($"--> {_inner.GetType().Name}.GetEstimatedTime()");
            var result = _inner.GetEstimatedTime();
            Log($"<-- {_inner.GetType().Name}.GetEstimatedTime = {result}");
            return result;
        }

        public bool IsAvailable(Order order)
        {
            Log($"--> {_inner.GetType().Name}.IsAvailable(order={order.Id})");
            var result = _inner.IsAvailable(order);
            Log($"<-- {_inner.GetType().Name}.IsAvailable = {result}");
            return result;
        }

        private void Log(string message) => _logger.Log(LogEvent.Info("DELIVERY", message));
    }
}
