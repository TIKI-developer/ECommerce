using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext
{
    public class ProductItem
    {
        private ProductId _id;
        private Quantity _quantity;
        private Price _currentPrice;
        private ProductType _productType;

        public ProductId Id => _id;
        public Quantity Quantity
        {
            get
            {
                return _quantity;
            }
            set
            {
                _quantity = value;
            }
        }
        public Weight Weight
        {
            get
            {
                return _productType.BaseWeight;
            }
        }
        public Price TotalPrice
        {
            get
            {
                return _currentPrice * Quantity.Value;
            }
        }

        private ProductItem(ProductId id, Quantity quantity, Price price, ProductType productType)
        {
            _id = id;
            _quantity = quantity;
            _currentPrice = price;
            _productType = productType;
        }

        public static ProductItem Create(ProductId id, Quantity quantity, Price price, ProductType productType)
        {
            return new ProductItem(id, quantity, price, productType);
        }

        public override string ToString()
        {
            return $"Id: {Id}\n" +
                   $"Quantity: {Quantity}\n" +
                   $"Weight: {Weight}\n" +
                   $"TotalPrice: {TotalPrice}";
        }
    }
}