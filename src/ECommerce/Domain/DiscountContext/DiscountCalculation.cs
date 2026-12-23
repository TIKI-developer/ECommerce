using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.DiscountContext;

public readonly record struct DiscountCalculation(
    Price OriginalProductsPrice,
    Price OriginalDeliveryPrice,
    decimal ProductDiscountPercentage = 0,
    decimal CashbackPercentage = 0,
    bool IsDeliveryFree = false)
{
    public Price ProductsPrice => OriginalProductsPrice *
        Math.Clamp(1m - ProductDiscountPercentage / 100m, 0m, 1m);

    public Price DeliveryPrice => IsDeliveryFree
        ? Price.Create(0, OriginalDeliveryPrice.Currency)
        : OriginalDeliveryPrice;

    public Price TotalPrice => ProductsPrice + DeliveryPrice;

    public Price Cashback => ProductsPrice * (CashbackPercentage / 100m);
}
