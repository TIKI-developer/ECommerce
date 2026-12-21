namespace ECommerce.Application.ProductContext.Dto;

public record CreateElectronicDto : CreateProductDto
{
    public required int WarrantyMonths { get; init; }
    public required int PowerConsumptionWatts { get; init; }
}
