using ECommerce.Domain.OrderContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.DeliveryContext;

public interface IDelivery
{
    string Region { get; }
    Price GetCost(Order order);
    Interval<DateTime> GetEstimatedTime();
    bool IsAvailable(Order order);
}
