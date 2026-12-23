namespace ECommerce.Domain.Shared.ValueObjects;

public readonly record struct Quantity : IComparable<Quantity>
{
    public int Value { get; }

    private Quantity(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public static Quantity Zero => default;

    public static Quantity Create(int value) => new(value);

    public Quantity Increment(int amount = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        return new(checked(Value + amount));
    }

    public Quantity Decrement(int amount = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        if (amount > Value)
        {
            throw new InvalidOperationException("Количество не может стать отрицательным.");
        }

        return new(Value - amount);
    }

    public int CompareTo(Quantity other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString();

    public static Quantity operator +(Quantity left, Quantity right) =>
        new(checked(left.Value + right.Value));

    public static Quantity operator -(Quantity left, Quantity right)
    {
        if (right.Value > left.Value)
        {
            throw new InvalidOperationException("Количество не может стать отрицательным.");
        }

        return new(left.Value - right.Value);
    }

    public static bool operator <(Quantity left, Quantity right) => left.Value < right.Value;
    public static bool operator >(Quantity left, Quantity right) => left.Value > right.Value;
    public static bool operator <=(Quantity left, Quantity right) => left.Value <= right.Value;
    public static bool operator >=(Quantity left, Quantity right) => left.Value >= right.Value;
}
