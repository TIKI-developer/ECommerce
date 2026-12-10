using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext;

namespace ECommerce.Core.Logging
{
    public sealed class LoggingDiscountProxy : IDiscount
    {
        private readonly IDiscount _inner;
        public LoggingDiscountProxy(IDiscount inner) => _inner = inner;

        public void Apply(Order order)
        {
            LoggingFacade.Discount($"--> {_inner.GetType().Name}.Apply(order={order.Id})");
            _inner.Apply(order);
            LoggingFacade.Discount($"<-- {_inner.GetType().Name}.Apply done");
        }
    }
}
