namespace ECommerce.Application.ProductContext.Dto;

public record CreateLaptopDto : CreateElectronicDto
{
    public int RamGb { get; init; }
    public int StorageGb { get; init; }
    public decimal ScreenSizeInches { get; init; }
}
