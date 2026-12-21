namespace ECommerce.Application.ProductContext.Dto;

public record CreateFoodDto : CreateProductDto
{
    public required DateOnly? ExpirationDate { get; init; }
    public required bool RequiresRefrigeration { get; init; }
}
