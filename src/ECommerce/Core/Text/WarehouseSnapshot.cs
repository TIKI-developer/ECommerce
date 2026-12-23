namespace ECommerce.Core.Text;

/// <summary>Данные склада, прочитанные из его строкового представления.</summary>
public sealed record WarehouseSnapshot(string Name, int Size, int Capacity);
