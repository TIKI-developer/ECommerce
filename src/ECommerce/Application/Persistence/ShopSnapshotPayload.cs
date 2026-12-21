namespace ECommerce.Application.Persistence;

public sealed record ShopSnapshotPayload
{
    public int Version { get; init; } = 1;
    public List<ProductData> ProductsData { get; init; } = [];
    public List<WarehouseStockData> WarehouseStock { get; init; } = [];
    public List<OrderData> OrdersData { get; init; } = [];
    public List<DiscountData> ActiveDiscounts { get; init; } = [];
    public List<ReservationData> ReservationsData { get; init; } = [];
    public OrderAccountingData OrderAccounting { get; init; } = new();
    public ShopSettingsData ShopSettings { get; init; } = new();
    public int ProductIdCounter { get; init; }
    public int OrderIdCounter { get; init; }
}
