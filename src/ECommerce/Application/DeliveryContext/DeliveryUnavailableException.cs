using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DeliveryContext;

public sealed class DeliveryUnavailableException : InvalidOperationException
{
    public OrderId OrderId { get; }
    public string DeliveryStrategy { get; }

    public DeliveryUnavailableException(OrderId orderId, string deliveryStrategy, string reason)
        : base($"Delivery '{deliveryStrategy}' is unavailable for order {orderId}: {reason}")
    {
        OrderId = orderId;
        DeliveryStrategy = deliveryStrategy;
    }
}
