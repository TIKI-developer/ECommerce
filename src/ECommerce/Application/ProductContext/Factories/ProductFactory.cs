using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public abstract class ProductFactory
{
    public Product CreateProduct(CreateProductDto dto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dto.Name);
        ArgumentNullException.ThrowIfNull(dto.Quantity);

        return CreateProductCore(dto);
    }

    protected abstract Product CreateProductCore(CreateProductDto dto);
}