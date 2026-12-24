using ECommerce.Core.Interfaces;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Application;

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

    internal WarehouseRegistry(IEnumerable<KeyValuePair<string, Warehouse>> warehouses)
    {
        ArgumentNullException.ThrowIfNull(warehouses);

        foreach (var (name, warehouse) in warehouses)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(warehouse);
            if (!_warehouses.TryAdd(name.Trim(), warehouse))
            {
                throw new ArgumentException($"Повторяется имя склада '{name}'.", nameof(warehouses));
            }
        }

        if (!_warehouses.TryGetValue(MainName, out var main))
        {
            throw new ArgumentException($"Снимок должен содержать основной склад '{MainName}'.", nameof(warehouses));
        }

        Main = main;
    }

    private ILogger? _logger;

    public Warehouse Main { get; }

    /// <summary>Подключает журнал ко всем существующим и будущим складам.</summary>
    public void AttachLogger(ILogger logger)
    {
        _logger = logger;
        foreach (var (name, warehouse) in _warehouses)
        {
            warehouse.AttachLogger(logger, name);
        }
    }

    public IEnumerable<string> Names => _warehouses.Keys.ToArray();
    internal IReadOnlyDictionary<string, Warehouse> Warehouses =>
        new Dictionary<string, Warehouse>(_warehouses, StringComparer.OrdinalIgnoreCase);

    public void Add(string name, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var normalizedName = name.Trim();
        if (_warehouses.ContainsKey(normalizedName))
        {
            throw new InvalidOperationException($"Склад '{normalizedName}' уже существует.");
        }

        var warehouse = Warehouse.Create([], capacity);
        if (_logger is not null)
        {
            warehouse.AttachLogger(_logger, normalizedName);
        }

        _warehouses.Add(normalizedName, warehouse);
    }

    public Warehouse Get(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var normalizedName = name.Trim();
        return _warehouses.TryGetValue(normalizedName, out var warehouse)
            ? warehouse
            : throw new KeyNotFoundException($"Склад '{normalizedName}' не найден.");
    }

    public Warehouse FindOwner(ProductId id) =>
        _warehouses.Values.FirstOrDefault(warehouse => warehouse.FindById(id) is not null)
        ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");
}
