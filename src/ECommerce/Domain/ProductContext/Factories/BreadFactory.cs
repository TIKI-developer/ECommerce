using ECommerce.Domain.ProductContext.Categories.Foods;
using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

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
