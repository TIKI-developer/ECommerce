namespace ECommerce.Application.ProductContext
{
    public readonly struct ProductId(int value)
    {
        public int Value { get; } = value;

        private static int _max;

        public static ProductId Create()
        {
            return new ProductId(++_max);
        }

        public static bool operator ==(ProductId a, ProductId b)
        {
            return a.Value == b.Value;
        }
        public static bool operator !=(ProductId a, ProductId b)
        {
            return a.Value != b.Value;
        }

        public override string ToString()
        {
            return Value.ToString();
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override bool Equals(object? obj)
        {
            return obj is ProductId other && this == other;
        }
    }
}
