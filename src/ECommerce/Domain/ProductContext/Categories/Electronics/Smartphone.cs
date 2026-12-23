using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext.Categories.Electronics;

public sealed class Smartphone : Electronic
{
    public int StorageGb { get; }
    public decimal ScreenSizeInches { get; }
    public int BatteryCapacityMah { get; }

    internal Smartphone(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        int warrantyMonths,
        int powerConsumptionWatts,
        int storageGb,
        decimal screenSizeInches,
        int batteryCapacityMah,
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
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(storageGb);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(screenSizeInches);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batteryCapacityMah);

        StorageGb = storageGb;
        ScreenSizeInches = screenSizeInches;
        BatteryCapacityMah = batteryCapacityMah;
    }

    private Smartphone(Smartphone source)
        : this(
            source.Name,
            source.Price,
            source.Quantity,
            source.Weight,
            source.WarrantyMonths,
            source.PowerConsumptionWatts,
            source.StorageGb,
            source.ScreenSizeInches,
            source.BatteryCapacityMah,
            source.Id)
    {
    }

    public static Smartphone Create(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        int warrantyMonths = 12,
        int powerConsumptionWatts = 25,
        int storageGb = 128,
        decimal screenSizeInches = 6.5m,
        int batteryCapacityMah = 5000)
    {
        return new Smartphone(
            name,
            price,
            quantity,
            weight,
            warrantyMonths,
            powerConsumptionWatts,
            storageGb,
            screenSizeInches,
            batteryCapacityMah);
    }

    public override Smartphone Clone() => new(this);
}
