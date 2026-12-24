using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.OrderContext;

/// <summary>Сохранённые финансовые итоги заказа после подтверждения оплаты.</summary>
internal readonly record struct OrderPaymentSnapshot(
    Price ProductsPrice,
    Price DeliveryPrice,
    Price TotalPrice,
    Price Cashback);
