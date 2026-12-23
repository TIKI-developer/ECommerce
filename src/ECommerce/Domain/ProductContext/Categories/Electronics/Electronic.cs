using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext.Categories.Electronics;

public abstract class Electronic : Product
{
    public int WarrantyMonths { get; }
    public int PowerConsumptionWatts { get; }

    protected Electronic(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        int warrantyMonths,
        int powerConsumptionWatts,
        ProductId? id = null)
        : base(name, price, quantity, weight, id)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(warrantyMonths);
        ArgumentOutOfRangeException.ThrowIfNegative(powerConsumptionWatts);

        WarrantyMonths = warrantyMonths;
        PowerConsumptionWatts = powerConsumptionWatts;
    }
}
