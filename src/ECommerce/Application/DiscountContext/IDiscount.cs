using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public interface IDiscount : IDiscountStrategy
    {
        void Apply(Order order);
    }
}
