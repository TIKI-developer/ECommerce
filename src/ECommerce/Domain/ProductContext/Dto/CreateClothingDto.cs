namespace ECommerce.Domain.ProductContext.Dto;

public record CreateClothingDto : CreateProductDto
{
    public required string Size { get; init; }
    public required string Material { get; init; }
    public required string Color { get; init; }
}
