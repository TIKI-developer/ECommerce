namespace ECommerce.Core.Text;

/// <summary>Данные заказа, прочитанные из его строкового представления.</summary>
public sealed record OrderSnapshot(int Id, string Customer, string Status, int Items, decimal ProductsPrice);
