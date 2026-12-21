namespace ECommerce.Application.ProductContext.Dto;

public record CreateFoodDto : CreateProductDto
{
    public DateOnly? ExpirationDate { get; init; }
    public bool RequiresRefrigeration { get; init; }
}
