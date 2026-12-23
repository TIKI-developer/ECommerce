using ECommerce.Domain.ProductContext;

namespace ECommerce.Application.Integration;

public sealed record OrderLineRequest(ProductId ProductId, int Quantity);
