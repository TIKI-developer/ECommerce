using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
    public class PickupDelivery(string region = "Default") : IDelivery
    {
        public string Region { get; } = region;

        public Price GetCost(Order order) => Price.Create(0);

        public Interval<DateTime> GetEstimatedTime() => new()
        {
            Start = DateTime.UtcNow.AddDays(1),
            End = DateTime.UtcNow.AddDays(3)
        };

        public bool IsAvailable(Order order) => true;
    }
}
