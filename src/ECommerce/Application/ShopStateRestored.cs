using ECommerce.Core.Interfaces;

namespace ECommerce.Application;

public sealed record ShopStateRestored(DateTimeOffset RestoredAt) : IEvent;
