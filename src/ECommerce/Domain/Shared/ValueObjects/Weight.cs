namespace ECommerce.Domain.Shared.ValueObjects;

public readonly record struct Weight : IComparable<Weight>
{
    private const decimal MilligramsInGram = 1_000m;
    private const decimal MilligramsInKilogram = 1_000_000m;

    private readonly decimal _milligrams;

    private Weight(decimal milligrams)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(milligrams);
        _milligrams = milligrams;
    }

    public static Weight Zero => default;

    public static Weight FromMilligrams(decimal value) => new(value);
    public static Weight FromGrams(decimal value) => new(value * MilligramsInGram);
    public static Weight FromKilograms(decimal value) => new(value * MilligramsInKilogram);

    public decimal Milligrams => _milligrams;
    public decimal Grams => _milligrams / MilligramsInGram;
    public decimal Kilograms => _milligrams / MilligramsInKilogram;

    public int CompareTo(Weight other) => _milligrams.CompareTo(other._milligrams);

    public static Weight operator +(Weight left, Weight right) =>
        new(left._milligrams + right._milligrams);

    public static Weight operator -(Weight left, Weight right)
    {
        if (right._milligrams > left._milligrams)
        {
            throw new InvalidOperationException("Вес не может стать отрицательным.");
        }

        return new(left._milligrams - right._milligrams);
    }

    public static Weight operator *(Weight weight, decimal multiplier) =>
        new(weight._milligrams * multiplier);

    public static Weight operator *(decimal multiplier, Weight weight) =>
        new(weight._milligrams * multiplier);

    public static bool operator <(Weight left, Weight right) => left._milligrams < right._milligrams;
    public static bool operator >(Weight left, Weight right) => left._milligrams > right._milligrams;
    public static bool operator <=(Weight left, Weight right) => left._milligrams <= right._milligrams;
    public static bool operator >=(Weight left, Weight right) => left._milligrams >= right._milligrams;

    public override string ToString() => _milligrams switch
    {
        >= MilligramsInKilogram => $"{Kilograms:0.###} kg",
        >= MilligramsInGram => $"{Grams:0.###} g",
        _ => $"{Milligrams:0.###} mg"
    };
}
