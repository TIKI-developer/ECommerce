using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Categories.Electronics;

public sealed class Laptop : Electronic
{
    public int RamGb { get; }
    public int StorageGb { get; }
    public decimal ScreenSizeInches { get; }

    internal Laptop(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        int warrantyMonths,
        int powerConsumptionWatts,
        int ramGb,
        int storageGb,
        decimal screenSizeInches,
        ProductId? id = null)
        : base(
            name,
            price,
            quantity,
            weight,
            warrantyMonths,
            powerConsumptionWatts,
            id)
    {
        if (ramGb <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ramGb));
        }

        if (storageGb <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(storageGb));
        }

        if (screenSizeInches <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(screenSizeInches));
        }

        RamGb = ramGb;
        StorageGb = storageGb;
        ScreenSizeInches = screenSizeInches;
    }

    private Laptop(Laptop source)
        : this(
            source.Name,
            source.Price,
            source.Quantity.Clone(),
            source.Weight,
            source.WarrantyMonths,
            source.PowerConsumptionWatts,
            source.RamGb,
            source.StorageGb,
            source.ScreenSizeInches,
            source.Id)
    {
    }

    public static Laptop Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        int warrantyMonths = 24,
        int powerConsumptionWatts = 65,
        int ramGb = 16,
        int storageGb = 512,
        decimal screenSizeInches = 15.6m)
    {
        return new Laptop(
            name,
            price,
            quantity,
            weight,
            warrantyMonths,
            powerConsumptionWatts,
            ramGb,
            storageGb,
            screenSizeInches);
    }

    public override Laptop Clone() => new(this);
}
