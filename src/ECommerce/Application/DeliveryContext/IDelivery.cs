using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
    public interface IDelivery
    {
        string Region { get; }
        Price GetCost(Order order);
        Interval<DateTime> GetEstimatedTime();
        bool IsAvailable(Order order);
    }
}
