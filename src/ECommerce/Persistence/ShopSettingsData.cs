namespace ECommerce.Persistence;

/// <summary>Настройки, реально присутствующие в текущей модели магазина.</summary>
public sealed record ShopSettingsData
{
    public int MaxActiveOrders { get; init; }
    public int WarehouseLoadLimit { get; init; }
    public Dictionary<string, int> WarehouseCapacities { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
