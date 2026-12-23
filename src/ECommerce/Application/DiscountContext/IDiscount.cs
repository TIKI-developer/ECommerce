using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext;

public interface IDiscount
{
    DiscountCalculation Apply(Order order, DiscountCalculation calculation);
    DiscountCalculation Cancel(Order order, DiscountCalculation calculation);
}
