using ECommerce.Domain.OrderContext;

namespace ECommerce.Persistence;

public sealed record OrderData
{
    public int Id { get; init; }
    public string Customer { get; init; } = string.Empty;
    public string Region { get; init; } = string.Empty;
    public OrderStatus Status { get; init; }
    public string DeliveryType { get; init; } = string.Empty;
    public string DeliveryRegion { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public List<OrderItemData> Items { get; init; } = [];
    public List<DiscountData> AppliedDiscounts { get; init; } = [];
    public OrderPaymentData? Payment { get; init; }
}
