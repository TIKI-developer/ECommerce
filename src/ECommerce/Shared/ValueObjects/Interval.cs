namespace ECommerce.Shared.ValueObjects
{
    public readonly struct Interval<T>
    {
        public T Start { get; init; }
        public T End { get; init; }

        public override string ToString() => $"{Start} - {End}";
    }
}
