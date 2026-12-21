namespace ECommerce.Application.ProductContext.Dto;

public record CreateBreadDto : CreateFoodDto
{
    public bool ContainsGluten { get; init; }
}
