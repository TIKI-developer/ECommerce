using ECommerce.Application.OrderContext;

namespace ECommerce.Application.DiscountContext
{
    public class CashbackDiscount : IDiscount
    {
        public float Percentage { get; }

        public CashbackDiscount(float percentage = 5f)
        {
            if (!float.IsFinite(percentage) || percentage < 0 || percentage > 100)
                throw new ArgumentOutOfRangeException(nameof(percentage));

            Percentage = percentage;
        }

        public void Apply(Order order) => order.RegisterDiscount(this);

        public DiscountCalculation Apply(DiscountCalculation calculation) =>
            calculation with
            {
                CashbackPercentage = calculation.CashbackPercentage + (decimal)Percentage
            };
    }
}
