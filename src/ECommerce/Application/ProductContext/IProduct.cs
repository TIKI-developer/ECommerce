using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext;

public interface IProduct
{
    ProductId Id { get; }
    string Name { get; }
    Price Price { get; }
    Quantity Quantity { get; }
    Weight Weight { get; }
    ProductCategory Category { get; }
    void Rename(string name);
    void SetPrice(Price newPrice);
    void UpdateWeight(Weight newWeight);
    IProduct Clone();
}