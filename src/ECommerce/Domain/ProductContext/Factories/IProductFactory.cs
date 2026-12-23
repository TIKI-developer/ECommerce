using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

public interface IProductFactory
{
    public Product CreateProduct(CreateProductDto dto);
}
