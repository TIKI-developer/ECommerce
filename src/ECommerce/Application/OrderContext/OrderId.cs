namespace ECommerce.Application.OrderContext
{
    public readonly record struct OrderId
    {
        public int Value { get; init; }

        private static int _max;

        internal static int CurrentMax => Volatile.Read(ref _max);

        private OrderId(int value)
        {
            Value = value;
        }

        public static OrderId Create() => new(Interlocked.Increment(ref _max));

        public static OrderId FromValue(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            return new OrderId(value);
        }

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

        public override string ToString()
        {
            return Value.ToString();
        }
    }
}
