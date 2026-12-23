using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext.Discounts;

public class CashbackDiscount : Discount
{
    public float Percentage { get; }

    public CashbackDiscount(float percentage = 5f)
    {
        if (!float.IsFinite(percentage) || percentage < 0 || percentage > 100)
            throw new ArgumentOutOfRangeException(nameof(percentage));

        Percentage = percentage;
    }

    protected override DiscountCalculation ApplyRule(Order order, DiscountCalculation calculation)
    {
        return calculation with
        {
            CashbackPercentage = calculation.CashbackPercentage + (decimal)Percentage
        };
    }

    protected override DiscountCalculation CancelRule(Order order, DiscountCalculation calculation)
    {
        return calculation with
        {
            CashbackPercentage = calculation.CashbackPercentage - (decimal)Percentage
        };
    }
}
