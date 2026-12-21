using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext
{
    public class ProductItem
    {
    private readonly ProductId _id;
    private readonly Quantity _quantity;
    private readonly Price _currentPrice;
    private readonly ProductType _productType;

        public ProductId Id => _id;
        public Quantity Quantity => _quantity.Clone();
        public Price PriceAtOrder => _currentPrice;
        public string Category => _productType.Category;
        public Weight Weight => _productType.BaseWeight;
        public Price TotalPrice => _currentPrice * _quantity.Value;

        private ProductItem(ProductId id, Quantity quantity, Price price, ProductType productType)
        {
        ArgumentNullException.ThrowIfNull(quantity);
        ArgumentNullException.ThrowIfNull(productType);
            _id = id;
        _quantity = quantity.Clone();
            _currentPrice = price;
            _productType = productType;
        }

        public static ProductItem Create(ProductId id, Quantity quantity, Price price, ProductType productType)
        {
            return new ProductItem(id, quantity, price, productType);
        }

        public ProductItem Clone() => new(_id, _quantity, _currentPrice, _productType);

        public override string ToString()
        {
            return $"Id: {Id}\n" +
                   $"Quantity: {Quantity}\n" +
                   $"Weight: {Weight}\n" +
                   $"TotalPrice: {TotalPrice}";
        }
    }
}