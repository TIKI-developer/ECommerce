using ECommerce.Application.ProductContext.Categories.Foods;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class BreadFactory : ProductFactory<CreateBreadDto>
{
    protected override Product CreateProductCore(CreateBreadDto dto)
    {
        return Bread.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            expirationDate: dto.ExpirationDate,
            containsGluten: dto.ContainsGluten);
    }
}
