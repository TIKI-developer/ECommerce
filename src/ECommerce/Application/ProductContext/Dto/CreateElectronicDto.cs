namespace ECommerce.Application.ProductContext.Dto;

public record CreateElectronicDto : CreateProductDto
{
    public int WarrantyMonths { get; init; }
    public int PowerConsumptionWatts { get; init; }
}
