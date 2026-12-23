using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext;

public abstract class Discount : IDiscount
{
    public DiscountCalculation Apply(Order order, DiscountCalculation calculation)
        => ApplyRule(order, calculation);

    public DiscountCalculation Cancel(Order order, DiscountCalculation calculation)
        => CancelRule(order, calculation);

    protected abstract DiscountCalculation ApplyRule(Order order, DiscountCalculation calculation);
    protected abstract DiscountCalculation CancelRule(Order order, DiscountCalculation calculation);
}
