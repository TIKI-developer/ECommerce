using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateClothingDto : CreateProductDto
{
    public string Size { get; init; }
    public string Material { get; init; }
    public string Color { get; init; }
}
