namespace ECommerce.Application.ProductContext.Dto;

public record CreateTShirtDto : CreateClothingDto
{
    public string SleeveType { get; init; }
}
