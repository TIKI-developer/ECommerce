using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
    public class CourierDeliver(string region = "Default") : IDelivery
    {
        public string Region { get; } = region;

        public Price GetCost(Order order) => Price.Create(500);

        public Interval<DateTime> GetEstimatedTime() => new()
        {
            Start = DateTime.UtcNow.AddDays(1),
            End = DateTime.UtcNow.AddDays(2)
        };

        public bool IsAvailable(Order order)
            => order.TotalWeight < Weight.Create(20, WeightMeasure.Kilogram);
    }
}
