using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Dto;

public readonly record struct CreateProductDto
{
    public string Name { get; init; }
    public Price Price { get; init; }
    public Quantity Quantity { get; init; }
    public Weight Weight { get; init; }
}
