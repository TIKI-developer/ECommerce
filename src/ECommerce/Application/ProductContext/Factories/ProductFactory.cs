using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public abstract class ProductFactory<TDto> where TDto : CreateProductDto
{
    public Product CreateProduct(TDto dto)
    {
        return CreateProductCore(dto);
    }

    protected abstract Product CreateProductCore(TDto dto);
}
