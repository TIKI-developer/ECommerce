using ECommerce.Domain.ProductContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Application.Integration;

/// <summary>Именованные склады. Основной склад "main" участвует в заказах.</summary>
public sealed class WarehouseRegistry
{
    public const string MainName = "main";

    private readonly Dictionary<string, Warehouse> _warehouses = new(StringComparer.OrdinalIgnoreCase);

    public WarehouseRegistry(Warehouse main)
    {
        ArgumentNullException.ThrowIfNull(main);
        Main = main;
        _warehouses.Add(MainName, main);
    }

    public Warehouse Main { get; }

    public IEnumerable<string> Names => _warehouses.Keys;

    public void Add(string name, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (_warehouses.ContainsKey(name))
        {
            throw new InvalidOperationException($"Склад '{name}' уже существует.");
        }

        _warehouses.Add(name, Warehouse.Create([], capacity));
    }

    public Warehouse Get(string name) =>
        _warehouses.TryGetValue(name, out var warehouse)
            ? warehouse
            : throw new KeyNotFoundException($"Склад '{name}' не найден.");

    public Warehouse FindOwner(ProductId id) =>
        _warehouses.Values.FirstOrDefault(warehouse => warehouse.FindById(id) is not null)
        ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");
}
