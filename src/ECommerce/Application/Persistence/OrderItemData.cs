using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Persistence;

public sealed record OrderItemData(
    int ProductId,
    int Quantity,
    decimal PriceAtOrder,
    Currency Currency,
    string Category,
    decimal Weight,
    WeightMeasure WeightMeasure);
