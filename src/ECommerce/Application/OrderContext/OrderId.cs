namespace ECommerce.Application.OrderContext
{
    public readonly record struct OrderId
    {
        public int Value { get; init; }

        private static int _max;

        private OrderId(int value)
        {
            Value = value;
        }

        public static OrderId Create()
        {
            return new OrderId(++_max);
        }

        public static OrderId FromValue(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            return new OrderId(value);
        }

        public override string ToString()
        {
            return Value.ToString();
        }
    }
}
