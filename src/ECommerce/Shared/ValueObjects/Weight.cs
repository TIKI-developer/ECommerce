namespace ECommerce.Shared.ValueObjects;

public readonly record struct Weight
{
    public decimal Value { get; }
    public WeightMeasure Measure { get; }

    private Weight(decimal value, WeightMeasure measure)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Вес не может быть отрицательным.");
        }

        if (!Enum.IsDefined(measure) || measure <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(measure));
        }

        Value = value;
        Measure = measure;
    }

    public static Weight Create(decimal value, WeightMeasure measure) =>
        new(value, measure);

    public static Weight CreateWithNewMeasure(Weight weight, WeightMeasure newMeasure)
    {
        if (!Enum.IsDefined(newMeasure) || newMeasure <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newMeasure));
        }

        return Create(weight.Value * (int)weight.Measure / (int)newMeasure, newMeasure);
    }

    public static bool operator <(Weight left, Weight right) =>
        ToMilligrams(left) < ToMilligrams(right);

    public static bool operator >(Weight left, Weight right) =>
        ToMilligrams(left) > ToMilligrams(right);

    public static bool operator <=(Weight left, Weight right) =>
        left < right || left == right;

    public static bool operator >=(Weight left, Weight right) =>
        left > right || left == right;

    public override string ToString() => $"{Value} {Measure}";

    private static decimal ToMilligrams(Weight weight) =>
        weight.Value * (int)weight.Measure;
}
