namespace ECommerce.Application.Persistence;

public sealed record ShopSettingsData
{
    public int MaxActiveOrders { get; init; }
    public int WarehouseLoadLimit { get; init; }
    public Dictionary<string, int> WarehouseCapacities { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
