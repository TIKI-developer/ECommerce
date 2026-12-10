using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.OrderContext
{
    public class ProductType
    {
        private string _category;
        private Weight _baseWeight;
        private Price _basePrice;

        public string Category => _category;
        public Weight BaseWeight => _baseWeight;
        public Price BasePrice => _basePrice;
        public static Dictionary<string, ProductType> Types { get; private set; } = [];

        private ProductType(string category, Weight baseWeight, Price basePrice)
        {
            _category = category;
            _baseWeight = baseWeight;
            _basePrice = basePrice;
            Types.Add(category, this);
        }

        public static ProductType Create(string category, Weight baseWeight, Price basePrice)
        {
            return new ProductType(category, baseWeight, basePrice);
        }

        public static ProductType GetType(string category)
        {
            return Types[category];
        }
    }
}
