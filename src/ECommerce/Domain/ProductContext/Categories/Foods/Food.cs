using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext.Categories.Foods;

public abstract class Food : Product
{
    public DateOnly? ExpirationDate { get; private set; }
    public bool RequiresRefrigeration { get; }

    protected Food(
        string name,
        Price price,
        Quantity quantity,
        Weight weight,
        DateOnly? expirationDate,
        bool requiresRefrigeration,
        ProductId? id = null)
        : base(name, price, quantity, weight, id)
    {
        ExpirationDate = expirationDate;
        RequiresRefrigeration = requiresRefrigeration;
    }

    public bool IsExpired(DateOnly date) =>
        ExpirationDate.HasValue && ExpirationDate.Value < date;

    public void UpdateExpirationDate(DateOnly? expirationDate)
    {
        ExpirationDate = expirationDate;
    }
}
