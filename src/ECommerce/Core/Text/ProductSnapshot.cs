namespace ECommerce.Core.Text;

/// <summary>Данные товара, прочитанные из его строкового представления.</summary>
public sealed record ProductSnapshot(int Id, string Type, string Name, decimal Price, int Quantity, decimal WeightKg);
