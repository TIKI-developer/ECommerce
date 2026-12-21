using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Categories.Foods;

public sealed class Bread : Food
{
    public bool ContainsGluten { get; }

    internal Bread(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        DateOnly? expirationDate,
        bool containsGluten,
        ProductId? id = null)
        : base(
            name,
            price,
            quantity,
            weight,
            expirationDate,
            false,
            id)
    {
        ContainsGluten = containsGluten;
    }

    private Bread(Bread source)
        : this(
            source.Name,
            source.Price,
            source.Quantity.Clone(),
            source.Weight,
            source.ExpirationDate,
            source.ContainsGluten,
            source.Id)
    {
    }

    public static Bread Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        DateOnly? expirationDate = null,
        bool containsGluten = true)
    {
        return new Bread(
            name,
            price,
            quantity,
            weight,
            expirationDate,
            containsGluten);
    }

    public override Bread Clone() => new(this);
}
