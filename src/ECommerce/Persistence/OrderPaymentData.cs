using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Persistence;

/// <summary>Итоги оплаты фиксируются, чтобы повторная загрузка не пересчитывала заказ.</summary>
public sealed record OrderPaymentData(
    decimal ProductsPrice,
    decimal DeliveryPrice,
    decimal TotalPrice,
    decimal Cashback,
    Currency Currency);
