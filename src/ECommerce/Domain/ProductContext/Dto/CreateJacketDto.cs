namespace ECommerce.Domain.ProductContext.Dto;

public record CreateJacketDto : CreateClothingDto
{
    public required bool IsWaterproof { get; init; }
    public required int WarmthLevel { get; init; }
}
