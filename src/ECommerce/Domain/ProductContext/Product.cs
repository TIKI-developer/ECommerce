using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext;

public abstract class Product
{
    public ProductId Id { get; }
    public string Name { get; private set; }
    public Price Price { get; private set; }
    public Quantity Quantity { get; private set; }
    public Weight Weight { get; private set; }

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
        Price.Create(price.Value, price.Currency);

        Id = actualId;
        Name = name;
        Price = price;
        Quantity = quantity;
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
        Weight = newWeight;
    }

    public void IncreaseQuantity(int amount = 1)
    {
        Quantity = Quantity.Increment(amount);
    }

    public void DecreaseQuantity(int amount = 1)
    {
        Quantity = Quantity.Decrement(amount);
    }

    public abstract Product Clone();

    public override string ToString()
    {
        return $"Id: {Id}\n" +
               $"Name: {Name}\n" +
               $"Price: {Price}\n" +
               $"Quantity: {Quantity}\n" +
               $"Weight: {Weight}";
    }
}
