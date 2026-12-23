namespace ECommerce.Domain.ProductContext.Dto;

public record CreateTShirtDto : CreateClothingDto
{
    public required string SleeveType { get; init; }
}
