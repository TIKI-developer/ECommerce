using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext.Discounts;

public class PercentDiscount : Discount
{
    public float Percentage { get; }

    public PercentDiscount(float percentage)
    {
        if (!float.IsFinite(percentage) || percentage < 0 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentage)
            );
        }

        Percentage = percentage;
    }

    protected override DiscountCalculation ApplyRule(Order order, DiscountCalculation calculation)
    {
        return calculation with
        {
            ProductDiscountPercentage = calculation.ProductDiscountPercentage + (decimal)Percentage
        };
    }

    protected override DiscountCalculation CancelRule(Order order, DiscountCalculation calculation)
    {
        return calculation with
        {
            ProductDiscountPercentage = calculation.ProductDiscountPercentage - (decimal)Percentage
        };
    }
}
