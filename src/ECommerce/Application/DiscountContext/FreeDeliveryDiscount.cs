using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class FreeDeliveryDiscount : IDiscount
    {
        public void Apply(Order order)
        {
            order.RegisterDiscount(this);
        }

        public DiscountCalculation Apply(DiscountCalculation calculation) =>
            calculation with { IsDeliveryFree = true };
    }
}
