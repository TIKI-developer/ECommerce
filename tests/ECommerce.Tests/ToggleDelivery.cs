using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Tests;

/// <summary>Учебная доставка, которую можно временно отключить.</summary>
internal sealed class ToggleDelivery : IDelivery
{
    public bool Enabled { get; set; } = true;
    public string Region => "Default";

    public Price GetCost(Order order) => Price.Create(300);

    public Interval<DateTime> GetEstimatedTime() => new()
    {
        Start = DateTime.UtcNow.AddDays(1),
        End = DateTime.UtcNow.AddDays(2)
    };

    public bool IsAvailable(Order order) => Enabled;
}
