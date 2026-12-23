using ECommerce.Core.Text;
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

    public override string ToString() => EntityText.Format("Product",
        ("type", GetType().Name), ("id", Id), ("name", Name), ("price", Price.Value),
        ("quantity", Quantity.Value), ("weightKg", Weight.Kilograms));

    public static ProductSnapshot Parse(string text) => TryParse(text, out var snapshot)
        ? snapshot!
        : throw new FormatException("Неверное строковое представление Product.");

    public static bool TryParse(string? text, out ProductSnapshot? snapshot)
    {
        snapshot = null;
        if (!EntityText.TryRead(text, "Product", out var fields)
            || !int.TryParse(fields.GetValueOrDefault("id"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id)
            || !fields.TryGetValue("type", out var type)
            || !fields.TryGetValue("name", out var name)
            || !decimal.TryParse(fields.GetValueOrDefault("price"), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var price)
            || !int.TryParse(fields.GetValueOrDefault("quantity"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var quantity)
            || !decimal.TryParse(fields.GetValueOrDefault("weightKg"), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var weight))
        {
            return false;
        }

        snapshot = new ProductSnapshot(id, type, name, price, quantity, weight);
        return true;
    }
}
