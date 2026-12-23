using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext;

public class ProductItem
{
    private readonly ProductType _productType;

    public ProductId Id { get; }
    public Quantity Quantity { get; }
    public Price PriceAtOrder { get; }
    public string Category => _productType.Category;
    public Weight Weight => _productType.BaseWeight;
    public Price TotalPrice => PriceAtOrder * Quantity.Value;

    private ProductItem(ProductId id,
                        Quantity quantity,
                        Price price,
                        ProductType productType)
    {
        ArgumentNullException.ThrowIfNull(productType);
        Id = id;
        Quantity = quantity;
        PriceAtOrder = price;
        _productType = productType;
    }

    public static ProductItem Create(ProductId id,
                                     Quantity quantity,
                                     Price price,
                                     ProductType productType)
    {
        return new ProductItem(id, quantity, price, productType);
    }

    public ProductItem Clone() => new(Id, Quantity, PriceAtOrder, _productType);

    public override string ToString()
    {
        return $"Id: {Id}\n" +
               $"Quantity: {Quantity}\n" +
               $"Weight: {Weight}\n" +
               $"TotalPrice: {TotalPrice}";
    }
}
