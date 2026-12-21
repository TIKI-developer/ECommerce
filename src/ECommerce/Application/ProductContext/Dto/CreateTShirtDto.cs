namespace ECommerce.Application.ProductContext.Dto;

public readonly record struct CreateTShirtDto : CreateClothingDto
{
    public string SleeveType { get; init; }
}
