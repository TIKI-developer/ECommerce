using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext.Discounts;

public class FreeDeliveryDiscount : Discount
{
    protected override DiscountCalculation ApplyRule(Order order, DiscountCalculation calculation)
    {
        return calculation with { IsDeliveryFree = true };
    }

    protected override DiscountCalculation CancelRule(Order order, DiscountCalculation calculation)
    {
        return calculation with { IsDeliveryFree = false };
    }
}
