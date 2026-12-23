using ECommerce.Domain.OrderContext;

namespace ECommerce.Domain.DiscountContext;

public interface IDiscount
{
    DiscountCalculation Apply(Order order, DiscountCalculation calculation);
    DiscountCalculation Cancel(Order order, DiscountCalculation calculation);
}
