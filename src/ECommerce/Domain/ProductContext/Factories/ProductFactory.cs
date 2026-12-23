using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

public abstract class ProductFactory<TDto> : IProductFactory where TDto : CreateProductDto
{
    public Product CreateProduct(TDto dto)
    {
        return CreateProductCore(dto);
    }

    Product IProductFactory.CreateProduct(CreateProductDto dto) =>
        dto is TDto typed
            ? CreateProduct(typed)
            : throw new ArgumentException($"Фабрика ожидает {typeof(TDto).Name}.", nameof(dto));

    protected abstract Product CreateProductCore(TDto dto);
}
