using ECommerce.Domain.ProductContext.Dto;
using ECommerce.Domain.ProductContext.Factories;

namespace ECommerce.Application.Commands.Products;

public sealed class AddProductCommand(IProductFactory factory, CreateProductDto dto) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        var product = factory.CreateProduct(dto);
        facade.AddProduct(product);
        return $"Товар добавлен, ID: {product.Id}";
    }
}
