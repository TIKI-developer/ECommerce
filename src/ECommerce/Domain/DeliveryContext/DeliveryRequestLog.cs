using ECommerce.Domain.OrderContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Domain.DeliveryContext;

public enum DeliveryRequestOutcome
{
    Calculated,
    CacheHit,
    Unavailable
}

public readonly record struct DeliveryRequestLogEntry(
    OrderId OrderId,
    string DeliveryStrategy,
    DeliveryRequestOutcome Outcome,
    decimal WeightKilograms,
    string Region,
    Price? Cost,
    string? Reason,
    DateTimeOffset OccurredAt);

public interface IDeliveryRequestLog
{
    void Record(DeliveryRequestLogEntry entry);
}

public sealed class InMemoryDeliveryRequestLog : IDeliveryRequestLog
{
    private readonly List<DeliveryRequestLogEntry> _entries = [];

    public IReadOnlyList<DeliveryRequestLogEntry> Entries => _entries.ToArray();

    public void Record(DeliveryRequestLogEntry entry) => _entries.Add(entry);
}
