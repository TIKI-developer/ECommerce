namespace ECommerce.Application.Persistence;

public sealed record WarehouseStockData(string WarehouseId, int ProductId, int Quantity);
