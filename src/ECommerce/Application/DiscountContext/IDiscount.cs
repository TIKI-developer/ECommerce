using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public interface IDiscount
    {
        void Apply(Order order);
    }
}
