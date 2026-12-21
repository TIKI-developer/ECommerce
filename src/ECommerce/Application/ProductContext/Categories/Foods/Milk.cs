using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Categories.Foods;

public sealed class Milk : Food
{
    public decimal FatPercentage { get; }
    public bool IsLactoseFree { get; }

    internal Milk(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        DateOnly? expirationDate,
        decimal fatPercentage,
        bool isLactoseFree,
        ProductId? id = null)
        : base(
            name,
            price,
            quantity,
            weight,
            expirationDate,
            true,
            id)
    {
        if (fatPercentage is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(fatPercentage));
        }

        FatPercentage = fatPercentage;
        IsLactoseFree = isLactoseFree;
    }

    private Milk(Milk source)
        : this(
            source.Name,
            source.Price,
            source.Quantity.Clone(),
            source.Weight,
            source.ExpirationDate,
            source.FatPercentage,
            source.IsLactoseFree,
            source.Id)
    {
    }

    public static Milk Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        DateOnly? expirationDate = null,
        decimal fatPercentage = 3.2m,
        bool isLactoseFree = false)
    {
        return new Milk(
            name,
            price,
            quantity,
            weight,
            expirationDate,
            fatPercentage,
            isLactoseFree);
    }

    public override Milk Clone() => new(this);
}
