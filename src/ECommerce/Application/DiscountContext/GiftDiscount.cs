using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class GiftDiscount : IDiscount
    {
        private readonly ProductItem _gift;

        public ProductItem Gift => _gift.Clone();

        public GiftDiscount(ProductItem gift)
        {
            ArgumentNullException.ThrowIfNull(gift);
            _gift = gift.Clone();
        }

        public void Apply(Order order)
        {
            if (order.RegisterDiscount(this))
            {
                order.AddItem(_gift);
            }
        }

        public DiscountCalculation Apply(DiscountCalculation calculation) => calculation;
    }
}
