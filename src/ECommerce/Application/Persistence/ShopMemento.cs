using System.Text.Json;

namespace ECommerce.Application.Persistence;

public sealed class ShopMemento
{
    private static readonly JsonSerializerOptions CopyOptions = new(JsonSerializerDefaults.General);
    private readonly ShopSnapshotPayload _payload;

    public int Version => _payload.Version;
    public string Checksum { get; }
    public IReadOnlyList<ProductData> ProductsData => CopyPayload().ProductsData.AsReadOnly();
    public IReadOnlyList<WarehouseStockData> WarehouseStock => CopyPayload().WarehouseStock.AsReadOnly();
    public IReadOnlyList<OrderData> OrdersData => CopyPayload().OrdersData.AsReadOnly();
    public IReadOnlyList<DiscountData> ActiveDiscounts => CopyPayload().ActiveDiscounts.AsReadOnly();
    public ShopSettingsData ShopSettings => CopyPayload().ShopSettings;
    public int ProductIdCounter => _payload.ProductIdCounter;
    public int OrderIdCounter => _payload.OrderIdCounter;

    internal ShopMemento(ShopSnapshotPayload payload, string checksum = "")
    {
        ArgumentNullException.ThrowIfNull(payload);
        _payload = Copy(payload);
        Checksum = checksum;
    }

    internal ShopSnapshotPayload CopyPayload() => Copy(_payload);

    internal ShopMemento WithChecksum(string checksum) => new(_payload, checksum);

    private static ShopSnapshotPayload Copy(ShopSnapshotPayload payload)
    {
        var json = JsonSerializer.Serialize(payload, CopyOptions);
        return JsonSerializer.Deserialize<ShopSnapshotPayload>(json, CopyOptions)
            ?? throw new ArgumentException("Не удалось скопировать снимок магазина.", nameof(payload));
    }
}
