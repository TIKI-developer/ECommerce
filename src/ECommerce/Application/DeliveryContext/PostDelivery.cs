using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext
{
    public class PostDelivery(string region = "Default") : IDelivery
    {
        public string Region { get; } = region;

        public Price GetCost(Order order) => Price.Create(200);

        public Interval<DateTime> GetEstimatedTime() => new()
        {
            Start = DateTime.UtcNow.AddDays(5),
            End = DateTime.UtcNow.AddDays(10)
        };

        public bool IsAvailable(Order order)
            => order.TotalWeight < Weight.Create(10, WeightMeasure.Kilogram);
    }
}
