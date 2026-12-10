namespace ECommerce.Shared.ValueObjects;

public sealed class Quantity
{
    public int Value { get; private set; }

    private Quantity(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public static Quantity Create(int value) => new(value);

    public int Increment(int amount = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        Value = checked(Value + amount);
        return Value;
    }

    public int Decrement(int amount = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        if (amount > Value)
        {
            throw new InvalidOperationException("Количество не может стать отрицательным.");
        }

        Value -= amount;
        return Value;
    }

    public Quantity Clone() => Create(Value);

    public override string ToString() => $"{Value}";
}
