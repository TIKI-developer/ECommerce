using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DiscountContext.Discounts;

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
