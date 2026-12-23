namespace ECommerce.Domain.ProductContext.Dto;

public record CreateMilkDto : CreateFoodDto
{
    public required decimal FatPercentage { get; init; }
    public required bool IsLactoseFree { get; init; }
}
