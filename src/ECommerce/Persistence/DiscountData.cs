namespace ECommerce.Persistence;

public sealed record DiscountData
{
    public string Type { get; init; } = string.Empty;
    public decimal? Percentage { get; init; }
    public decimal? CashbackRate { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset? ValidUntil { get; init; }
    public int? OrderId { get; init; }
    public OrderItemData? Gift { get; init; }
}
