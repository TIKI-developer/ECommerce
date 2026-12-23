using ECommerce.Domain.ProductContext;

namespace ECommerce.Application;

public sealed record OrderLineRequest(ProductId ProductId, int Quantity);
