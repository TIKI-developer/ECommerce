using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Categories.Clothes;

public sealed class TShirt : Clothing
{
    public string SleeveType { get; }

    internal TShirt(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        string size,
        string material,
        string color,
        string sleeveType,
        ProductId? id = null)
    : base(name, price, quantity, weight, size, material, color, id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sleeveType);
        SleeveType = sleeveType;
    }

    private TShirt(TShirt source)
        : this(
            source.Name,
            source.Price,
            source.Quantity.Clone(),
            source.Weight,
            source.Size,
            source.Material,
            source.Color,
            source.SleeveType,
            source.Id)
    {
    }


    public static TShirt Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        string size = "M",
        string material = "Cotton",
        string color = "White",
        string sleeveType = "Short")
    {
        return new TShirt(
            name,
            price,
            quantity,
            weight,
            size,
            material,
            color,
            sleeveType);
    }

    public override TShirt Clone() => new(this);
}
