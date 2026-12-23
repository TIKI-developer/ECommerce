using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.OrderContext;

public sealed class ProductType
{
    public string Category { get; }
    public Weight BaseWeight { get; }
    public Price BasePrice { get; }

    private ProductType(string category, Weight baseWeight, Price basePrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        Category = category;
        BaseWeight = Weight.FromKilograms(baseWeight.Kilograms);
        BasePrice = Price.Create(basePrice.Value, basePrice.Currency);
    }

    public static ProductType Create(string category, Weight baseWeight, Price basePrice)
    {
        return new ProductType(category, baseWeight, basePrice);
    }
}
