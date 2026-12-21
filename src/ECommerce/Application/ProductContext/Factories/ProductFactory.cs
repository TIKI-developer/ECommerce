using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public abstract class ProductFactory
{
    public Product CreateProduct(CreateProductDto dto)
    {
        return CreateProductCore(dto);
    }

    protected abstract Product CreateProductCore(CreateProductDto dto);
}
