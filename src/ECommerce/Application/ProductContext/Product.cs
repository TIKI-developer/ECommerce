using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext;

public abstract class Product : IProduct
{
    public ProductId Id { get; }
    public string Name { get; private set; }
    public Price Price { get; private set; }
    public Quantity Quantity { get; }
    public Weight Weight { get; private set; }
    public abstract ProductCategory Category { get; }

    protected Product(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        ProductId? id = null)
    {
        var actualId = id ?? ProductId.Create();

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actualId.Value, nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(quantity);
        Price.Create(price.Value, price.Currency);
        Weight.Create(weight.Value, weight.Measure);

        Id = actualId;
        Name = name;
        Price = price;
        Quantity = quantity.Clone();
        Weight = weight;
    }


    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public void SetPrice(Price newPrice)
    {
        Price = Price.Create(newPrice.Value, newPrice.Currency);
    }

    public void UpdateWeight(Weight newWeight)
    {
        Weight = Weight.Create(newWeight.Value, newWeight.Measure);
    }

    public abstract Product Clone();

    IProduct IProduct.Clone() => Clone();

    public override string ToString()
    {
        return $"Id: {Id}\n" +
               $"Name: {Name}\n" +
               $"Category: {Category}\n" +
               $"Price: {Price}\n" +
               $"Quantity: {Quantity}\n" +
               $"Weight: {Weight}";
    }
}
