using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateProductDto
{
    public required string Name { get; init; }
    public required Price Price { get; init; }
    public required Quantity Quantity { get; init; }
    public required Weight Weight { get; init; }
}
