using ECommerce.Application.OrderContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.DeliveryContext;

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
