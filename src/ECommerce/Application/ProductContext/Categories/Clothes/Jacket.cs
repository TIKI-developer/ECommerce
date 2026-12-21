using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Categories.Clothes;

public sealed class Jacket : Clothing
{
    public bool IsWaterproof { get; }
    public int WarmthLevel { get; }

    internal Jacket(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        string size,
        string material,
        string color,
        bool isWaterproof,
        int warmthLevel,
        ProductId? id = null)
        : base(name, price, quantity, weight, size, material, color, id)
    {
        if (warmthLevel is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(warmthLevel));
        }

        IsWaterproof = isWaterproof;
        WarmthLevel = warmthLevel;
    }

    private Jacket(Jacket source)
        : this(
            source.Name,
            source.Price,
            source.Quantity.Clone(),
            source.Weight,
            source.Size,
            source.Material,
            source.Color,
            source.IsWaterproof,
            source.WarmthLevel,
            source.Id)
    {
    }

    public static Jacket Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        string size = "M",
        string material = "Polyester",
        string color = "Black",
        bool isWaterproof = false,
        int warmthLevel = 3)
    {
        return new Jacket(
            name,
            price,
            quantity,
            weight,
            size,
            material,
            color,
            isWaterproof,
            warmthLevel);
    }

    public override Jacket Clone() => new(this);
}