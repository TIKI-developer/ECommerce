using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext.Categories.Clothes;

public abstract class Clothing : Product
{
    public string Size { get; }
    public string Material { get; }
    public string Color { get; }

    protected Clothing(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        string size,
        string material,
        string color,
        ProductId? id = null)
        : base(name, price, quantity, weight, id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(size);
        ArgumentException.ThrowIfNullOrWhiteSpace(material);
        ArgumentException.ThrowIfNullOrWhiteSpace(color);

        Size = size;
        Material = material;
        Color = color;
    }

    public bool IsAvailableInSize(string size) =>
        string.Equals(Size, size, StringComparison.OrdinalIgnoreCase);
}
