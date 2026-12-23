namespace ECommerce.Domain.ProductContext.Dto;

public record CreateBreadDto : CreateFoodDto
{
    public required bool ContainsGluten { get; init; }
}
