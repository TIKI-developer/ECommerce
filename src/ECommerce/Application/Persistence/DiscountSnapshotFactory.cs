using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Persistence;

internal static class DiscountSnapshotFactory
{
    public static DiscountData Capture(IDiscount discount, int orderId, bool isActive)
    {
        ArgumentNullException.ThrowIfNull(discount);
        return discount switch
        {
            PercentDiscount percent => new DiscountData
            {
                Type = "percent", Percentage = (decimal)percent.Percentage,
                IsActive = isActive, OrderId = orderId
            },
            CashbackDiscount cashback => new DiscountData
            {
                Type = "cashback", Percentage = (decimal)cashback.Percentage,
                IsActive = isActive, OrderId = orderId
            },
            FreeDeliveryDiscount => new DiscountData
            {
                Type = "free-delivery", IsActive = isActive, OrderId = orderId
            },
            GiftDiscount gift => new DiscountData
            {
                Type = "gift", IsActive = isActive, OrderId = orderId,
                Gift = Capture(gift.Gift)
            },
            _ => throw new ArgumentException($"Неподдерживаемый тип скидки: {discount.GetType().Name}.", nameof(discount))
        };
    }

    public static IDiscount Restore(DiscountData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Type switch
        {
            "percent" => new PercentDiscount((float)RequiredPercentage(data)),
            "cashback" => new CashbackDiscount((float)RequiredPercentage(data)),
            "free-delivery" => new FreeDeliveryDiscount(),
            "gift" => new GiftDiscount(Restore(data.Gift
                ?? throw new ArgumentException("Для скидки-подарка отсутствуют данные подарка.", nameof(data)))),
            _ => throw new ArgumentException($"Неизвестный тип скидки '{data.Type}'.", nameof(data))
        };
    }

    public static OrderItemData Capture(ProductItem item) => new(
        item.Id.Value,
        item.Quantity.Value,
        item.PriceAtOrder.Value,
        item.PriceAtOrder.Currency,
        item.Category,
        item.Weight.Value,
        item.Weight.Measure);

    public static ProductItem Restore(OrderItemData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(data.ProductId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(data.Quantity);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Category);
        if (!Enum.IsDefined(data.Currency) || !Enum.IsDefined(data.WeightMeasure))
        {
            throw new ArgumentException("Позиция заказа содержит неизвестную валюту или единицу веса.", nameof(data));
        }

        var price = Price.Create(data.PriceAtOrder, data.Currency);
        var weight = Weight.Create(data.Weight, data.WeightMeasure);
        var type = ProductType.Create(data.Category, weight, price);
        return ProductItem.Create(new ProductId(data.ProductId), Quantity.Create(data.Quantity), price, type);
    }

    private static decimal RequiredPercentage(DiscountData data) =>
        data.Percentage ?? throw new ArgumentException("Для процентной скидки отсутствует значение.", nameof(data));
}
