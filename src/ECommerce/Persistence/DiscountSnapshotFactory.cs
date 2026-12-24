using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.DiscountContext.Discounts;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Persistence;

internal static class DiscountSnapshotFactory
{
    public static DiscountData Capture(IDiscount discount, int orderId, bool isActive)
    {
        ArgumentNullException.ThrowIfNull(discount);

        return discount switch
        {
            PercentDiscount percent => new DiscountData
            {
                Type = "percent",
                Percentage = (decimal)percent.Percentage,
                IsActive = isActive,
                OrderId = orderId
            },
            CashbackDiscount cashback => new DiscountData
            {
                Type = "cashback",
                CashbackRate = (decimal)cashback.Percentage,
                IsActive = isActive,
                OrderId = orderId
            },
            FreeDeliveryDiscount => new DiscountData
            {
                Type = "free-delivery",
                IsActive = isActive,
                OrderId = orderId
            },
            GiftDiscount gift => new DiscountData
            {
                Type = "gift",
                IsActive = isActive,
                OrderId = orderId,
                Gift = Capture(gift.Gift)
            },
            _ => throw new ArgumentException(
                $"Неподдерживаемый тип скидки: {discount.GetType().Name}.", nameof(discount))
        };
    }

    public static IDiscount Restore(DiscountData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Type switch
        {
            "percent" => new PercentDiscount((float)RequiredPercentage(data)),
            "cashback" => new CashbackDiscount((float)RequiredCashbackRate(data)),
            "free-delivery" => new FreeDeliveryDiscount(),
            "gift" => new GiftDiscount(Restore(data.Gift
                ?? throw new ArgumentException("Для скидки-подарка отсутствуют данные подарка.", nameof(data)))),
            _ => throw new ArgumentException($"Неизвестный тип скидки '{data.Type}'.", nameof(data))
        };
    }

    public static OrderItemData Capture(ProductItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new OrderItemData(
            item.Id.Value,
            item.Quantity.Value,
            item.PriceAtOrder.Value,
            item.PriceAtOrder.Currency,
            item.Category,
            item.Weight.Kilograms);
    }

    public static ProductItem Restore(OrderItemData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(data.ProductId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(data.Quantity);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Category);
        if (!Enum.IsDefined(data.Currency) || data.WeightKilograms < 0)
        {
            throw new ArgumentException("Позиция заказа содержит неизвестную валюту или некорректный вес.", nameof(data));
        }

        var price = Price.Create(data.PriceAtOrder, data.Currency);
        var weight = Weight.FromKilograms(data.WeightKilograms);
        var type = ProductType.Create(data.Category, weight, price);
        return ProductItem.Create(new ProductId(data.ProductId), Quantity.Create(data.Quantity), price, type);
    }

    private static decimal RequiredPercentage(DiscountData data) =>
        data.Percentage ?? throw new ArgumentException("Для процентной скидки отсутствует значение.", nameof(data));

    private static decimal RequiredCashbackRate(DiscountData data) =>
        data.CashbackRate ?? throw new ArgumentException("Для кэшбэка отсутствует ставка.", nameof(data));
}
