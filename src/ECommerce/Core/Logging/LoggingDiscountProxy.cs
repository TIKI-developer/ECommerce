using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging
{
    public sealed class LoggingDiscountProxy : IDiscount
    {
        private readonly IDiscount _inner;
        private readonly ILogger _logger;

        public LoggingDiscountProxy(IDiscount inner, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(inner);
            _inner = inner;
            _logger = logger ?? new ConsoleLogger();
        }

        public void Apply(Order order)
        {
            Log($"--> {_inner.GetType().Name}.Apply(order={order.Id})");
            try
            {
                _inner.Apply(order);
                Log($"<-- {_inner.GetType().Name}.Apply done");
            }
            catch (Exception exception)
            {
                _logger.Log(LogEvent.Error("ERROR", exception.Message));
                throw;
            }
        }

        public DiscountCalculation Apply(DiscountCalculation calculation)
        {
            Log($"--> {_inner.GetType().Name}.Apply(calculation)");
            try
            {
                var result = _inner.Apply(calculation);
                Log($"<-- {_inner.GetType().Name}.Apply = {result}");
                return result;
            }
            catch (Exception exception)
            {
                _logger.Log(LogEvent.Error("ERROR", exception.Message));
                throw;
            }
        }

        private void Log(string message) => _logger.Log(LogEvent.Info("DISCOUNT", message));
    }
}
