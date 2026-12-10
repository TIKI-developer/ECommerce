using ECommerce.Application.DeliveryContext;
using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Core.Logging
{
    public sealed class LoggingDeliveryProxy : IDelivery
    {
        private readonly IDelivery _inner;
        public LoggingDeliveryProxy(IDelivery inner) => _inner = inner;

        public string Region => _inner.Region;

        public Price GetCost(Order order)
        {
            LoggingFacade.Delivery($"--> {_inner.GetType().Name}.GetCost(order={order.Id})");
            var result = _inner.GetCost(order);
            LoggingFacade.Delivery($"<-- {_inner.GetType().Name}.GetCost = {result}");
            return result;
        }

        public Interval<DateTime> GetEstimatedTime()
        {
            LoggingFacade.Delivery($"--> {_inner.GetType().Name}.GetEstimatedTime()");
            var result = _inner.GetEstimatedTime();
            LoggingFacade.Delivery($"<-- {_inner.GetType().Name}.GetEstimatedTime = {result}");
            return result;
        }

        public bool IsAvailable(Order order)
        {
            LoggingFacade.Delivery($"--> {_inner.GetType().Name}.IsAvailable(order={order.Id})");
            var result = _inner.IsAvailable(order);
            LoggingFacade.Delivery($"<-- {_inner.GetType().Name}.IsAvailable = {result}");
            return result;
        }
    }
}
