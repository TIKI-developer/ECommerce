namespace ECommerce.Application.Persistence;

public sealed record OrderAccountingData
{
    public decimal Turnover { get; init; }
    public Dictionary<string, decimal> CustomerBonuses { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<int, decimal> PaidAmounts { get; init; } = [];
    public Dictionary<int, decimal> PaidCashbacks { get; init; } = [];
}
