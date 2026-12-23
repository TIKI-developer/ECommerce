using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;

namespace ECommerce.Domain.DiscountContext.Discounts;

public class GiftDiscount : Discount
{
    private readonly ProductItem _gift;

    public ProductItem Gift => _gift.Clone();

    public ProductId GiftId => _gift.Id;

    public GiftDiscount(ProductItem gift)
    {
        ArgumentNullException.ThrowIfNull(gift);

        if (gift.PriceAtOrder.Value != 0)
        {
            throw new ArgumentException(
                "Подарочный товар должен иметь нулевую стоимость.",
                nameof(gift));
        }

        _gift = gift.Clone();
    }

    protected override DiscountCalculation ApplyRule(
        Order order,
        DiscountCalculation calculation)
        => calculation;

    protected override DiscountCalculation CancelRule(
        Order order,
        DiscountCalculation calculation)
        => calculation;
}
