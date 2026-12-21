namespace ECommerce.Application.ProductContext.Dto;

public record CreateBreadDto : CreateFoodDto
{
    public required bool ContainsGluten { get; init; }
}
