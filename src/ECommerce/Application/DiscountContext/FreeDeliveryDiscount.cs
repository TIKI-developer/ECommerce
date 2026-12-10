using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class FreeDeliveryDiscount : IDiscount
    {
        public void Apply(Order order)
        {
            order.RegisterDiscount(this);
        }
    }
}
