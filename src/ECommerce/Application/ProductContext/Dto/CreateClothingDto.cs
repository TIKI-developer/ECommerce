using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Dto;

public readonly record struct CreateClothingDto : CreateProductDto
{
    public string Name { get; init; }
    public Price Price { get; init; }
    public Quantity Quantity { get; init; }
    public Weight Weight { get; init; }
    public string Size { get; init; }
    public string Material { get; init; }
    public string Color { get; init; }
}
