using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class PercentDiscount : IDiscount
    {
        public float Percentage { get; }

        public PercentDiscount(float percentage)
        {
            if (!float.IsFinite(percentage) || percentage < 0 || percentage > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(percentage)
                );
            }

            Percentage = percentage;
        }

        public void Apply(Order order)
        {
            order.RegisterDiscount(this);
        }

        public DiscountCalculation Apply(DiscountCalculation calculation) =>
            calculation with
            {
                ProductDiscountPercentage = calculation.ProductDiscountPercentage + (decimal)Percentage
            };
    }
}
