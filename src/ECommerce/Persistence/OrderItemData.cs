using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Persistence;

public sealed record OrderItemData(
    int ProductId,
    int Quantity,
    decimal PriceAtOrder,
    Currency Currency,
    string Category,
    decimal WeightKilograms);
