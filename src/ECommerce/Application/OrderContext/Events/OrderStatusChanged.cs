using ECommerce.Core.Interfaces;

namespace ECommerce.Application.OrderContext.Events
{
    public readonly struct OrderStatusChanged : IEvent
    {
        public OrderId Id { get; init; }
        public OrderStatus OldStatus { get; init; }
        public OrderStatus NewStatus { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
