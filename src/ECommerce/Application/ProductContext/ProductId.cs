namespace ECommerce.Application.ProductContext
{
    public readonly struct ProductId
    {
        public int Value { get; }

        private static int _max;

        internal static int CurrentMax => Volatile.Read(ref _max);

        public ProductId(int value)
        {
            Value = value;
        }

        public static ProductId Create() => new(Interlocked.Increment(ref _max));

        internal static void EnsureAtLeast(int value)
        {
            var current = Volatile.Read(ref _max);
            while (value > current)
            {
                var previous = Interlocked.CompareExchange(ref _max, value, current);
                if (previous == current)
                {
                    break;
                }

                current = previous;
            }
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
