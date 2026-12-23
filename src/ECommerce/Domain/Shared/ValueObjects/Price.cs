namespace ECommerce.Domain.Shared.ValueObjects;

public readonly record struct Price
{
    private const int DecimalPlaces = 2;

    public decimal Value { get; }
    public Currency Currency { get; }

    private Price(decimal value, Currency currency)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Цена не может быть отрицательной.");
        }

        if (!Enum.IsDefined(currency))
        {
            throw new ArgumentOutOfRangeException(nameof(currency));
        }

        Value = value;
        Currency = currency;
    }

    /// <summary>
    /// Creates a price rounded to two decimal places using midpoint rounding away from zero.
    /// </summary>
    public static Price Create(decimal value, Currency currency = Currency.RUB)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        var roundedValue = decimal.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);
        return new(roundedValue, currency);
    }

    public static Price operator +(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return Create(left.Value + right.Value, left.Currency);
    }

    public static Price operator -(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return Create(left.Value - right.Value, left.Currency);
    }

    public static Price operator *(Price price, decimal multiplier) =>
        Create(price.Value * multiplier, price.Currency);

    public static Price operator /(Price price, decimal divisor)
    {
        if (divisor == 0)
        {
            throw new DivideByZeroException();
        }

        return Create(price.Value / divisor, price.Currency);
    }

    public static bool operator <(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return left.Value < right.Value;
    }

    public static bool operator >(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return left.Value > right.Value;
    }

    public static bool operator <=(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return left.Value <= right.Value;
    }

    public static bool operator >=(Price left, Price right)
    {
        EnsureSameCurrency(left, right);
        return left.Value >= right.Value;
    }

    public override string ToString() => $"{Value} {Currency}";

    private static void EnsureSameCurrency(Price left, Price right)
    {
        if (left.Currency != right.Currency)
        {
            throw new InvalidOperationException("Нельзя сравнивать или складывать цены в разных валютах.");
        }
    }
}
