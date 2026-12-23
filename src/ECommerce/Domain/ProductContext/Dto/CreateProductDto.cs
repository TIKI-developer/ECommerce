using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.ProductContext.Dto;

public record CreateProductDto
{
    public required string Name { get; init; }
    public required Price Price { get; init; }
    public required Quantity Quantity { get; init; }
    public required Weight Weight { get; init; }
}
