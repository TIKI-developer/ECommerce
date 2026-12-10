using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class GiftDiscount(ProductItem gift) : IDiscount
    {
        public ProductItem Gift { get; private set; } = gift;

        public void Apply(Order order)
        {
            order.RegisterDiscount(this);
            order.AddItem(Gift);
        }
    }
}
