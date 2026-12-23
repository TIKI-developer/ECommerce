using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Core.Text;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;
using System.Collections;

namespace ECommerce.Domain.WarehouseContext;

public class Warehouse : IEnumerable<Product>
{
    private readonly List<Product> _products;
    private readonly int _maxSize;
    private ILogger? _logger;

    public string Name { get; private set; } = "main";

    public IReadOnlyList<Product> Products =>
        _products.Select(product => product.Clone()).ToList();
    public int CurrentSize => _products.Count;
    public int MaxSize => _maxSize;
    public int Count => _products.Count;

    private Warehouse(ICollection<Product> products, int maxSize)
    {
        ValidateProducts(products, maxSize);
        _products = [.. products.Select(product => product.Clone())];
        _maxSize = maxSize;
    }

    private Warehouse(Warehouse other)
    {
        ArgumentNullException.ThrowIfNull(other);

        _maxSize = other.MaxSize;
        _products = [.. other._products.Select(product => product.Clone())];
    }

    public static Warehouse Create(ICollection<Product> products, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(products);
        return new Warehouse(products, maxSize);
    }

    public void AddProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (CurrentSize >= MaxSize)
        {
            throw new InvalidOperationException("Склад заполнен.");
        }

        if (_products.Any(existing => existing.Id == product.Id))
        {
            throw new InvalidOperationException(
                $"Товар с идентификатором {product.Id} уже находится на складе.");
        }

        _products.Add(product.Clone());
        LogOperation($"added {product}");
    }

    public void RemoveById(ProductId id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id)
            ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");

        _products.Remove(product);
        LogOperation($"removed {product}");
    }

    public void RemoveByIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, CurrentSize);

        var product = _products[index];
        _products.RemoveAt(index);
        LogOperation($"removed {product}");
    }

    public Product? FindById(ProductId id)
    {
        return _products.FirstOrDefault(product => product.Id == id)?.Clone();
    }

    public void UpdateProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        var index = _products.FindIndex(existing => existing.Id == product.Id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"Товар с идентификатором {product.Id} не найден.");
        }

        _products[index] = product.Clone();
        LogOperation($"updated {product}");
    }

    public ICollection<Product> FindByPrice(Price minPrice, Price maxPrice)
    {
        if (minPrice.Currency != maxPrice.Currency)
        {
            throw new InvalidOperationException(
                "Границы диапазона должны быть в одной валюте.");
        }

        var products = _products
            .Where(product => product.Price > minPrice && product.Price < maxPrice)
            .Select(product => product.Clone())
            .ToList();

        return products;
    }

    public void TransferTo(ProductId productId, Warehouse other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(this, other))
        {
            throw new InvalidOperationException(
                "Cannot transfer a product to the same warehouse.");
        }

        var product = _products.FirstOrDefault(p => p.Id.Value == productId.Value)
            ?? throw new KeyNotFoundException(
                $"Product with ID {productId.Value} was not found in the source warehouse.");

        if (other._products.Any(p => p.Id.Value == productId.Value))
        {
            throw new InvalidOperationException(
                $"Product with ID {productId.Value} already exists in the target warehouse.");
        }

        if (other.Count >= other.MaxSize)
        {
            throw new InvalidOperationException("Target warehouse capacity exceeded.");
        }

        var transferredProduct = product.Clone();
        _products.Remove(product);
        other._products.Add(transferredProduct);
        LogOperation($"moved {transferredProduct.Name} to warehouse {other.Name}");
    }

    public Product Begin()
    {
        return _products.FirstOrDefault()?.Clone()
            ?? throw new InvalidOperationException("Нельзя получить первый товар пустого склада.");
    }

    public Product End()
    {
        return _products.LastOrDefault()?.Clone()
            ?? throw new InvalidOperationException("Нельзя получить последний товар пустого склада.");
    }

    public IEnumerator<Product> GetEnumerator()
    {
        var snapshot = _products.Select(product => product.Clone()).ToArray();
        return ((IEnumerable<Product>)snapshot).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public Warehouse Clone()
    {
        return new Warehouse(this);
    }

    public override string ToString() => EntityText.Format("Warehouse",
        ("name", Name), ("size", CurrentSize), ("capacity", MaxSize));

    public static WarehouseSnapshot Parse(string text) => TryParse(text, out var snapshot)
        ? snapshot!
        : throw new FormatException("Неверное строковое представление Warehouse.");

    public static bool TryParse(string? text, out WarehouseSnapshot? snapshot)
    {
        snapshot = null;
        if (!EntityText.TryRead(text, "Warehouse", out var fields)
            || !fields.TryGetValue("name", out var name)
            || !int.TryParse(fields.GetValueOrDefault("size"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var size)
            || !int.TryParse(fields.GetValueOrDefault("capacity"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var capacity))
        {
            return false;
        }

        snapshot = new WarehouseSnapshot(name, size, capacity);
        return true;
    }

    /// <summary>Подключает журнал операций склада.</summary>
    public void AttachLogger(ILogger logger, string name)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _logger = logger;
        Name = name;
    }

    public void Receive(ProductId id, int amount) =>
        ChangeStock(id, product => product.IncreaseQuantity(amount), $"received {amount} units of");

    public void WriteOff(ProductId id, int amount) =>
        ChangeStock(id, product => product.DecreaseQuantity(amount), $"written off {amount} units of");

    public void Reserve(ProductId id, int amount) =>
        ChangeStock(id, product => product.DecreaseQuantity(amount), $"reserved {amount} units of");

    public void Release(ProductId id, int amount) =>
        ChangeStock(id, product => product.IncreaseQuantity(amount), $"released {amount} units of");

    /// <summary>Фиксирует отгрузку: остаток уже списан при резервировании.</summary>
    public void ConfirmShipment(ProductId id, int amount) =>
        LogOperation($"shipped {amount} units of {Require(id).Name}");

    public void LogStock() => LogOperation(
        "stock: " + string.Join(", ", _products.Select(product => $"{product.Name}={product.Quantity}")));

    private void ChangeStock(ProductId id, Action<Product> change, string operation)
    {
        var product = Require(id);
        change(product);
        LogOperation($"{operation} {product.Name}; {product}");
    }

    private Product Require(ProductId id) =>
        _products.FirstOrDefault(product => product.Id == id)
        ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");

    private void LogOperation(string message) =>
        _logger?.Log(LogEvent.Info("WAREHOUSE", $"warehouse {Name}: {message}"));

    private static void ValidateProducts(ICollection<Product> products, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(products);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSize);

        if (products.Count > maxSize)
        {
            throw new ArgumentException(
                "Количество товаров не может превышать вместимость склада.",
                nameof(products));
        }

        if (products.Any(product => product is null))
        {
            throw new ArgumentException(
                "Склад не может содержать null вместо товара.",
                nameof(products));
        }

        if (products.Select(product => product.Id).Distinct().Count() != products.Count)
        {
            throw new ArgumentException(
                "Склад не может содержать товары с одинаковыми идентификаторами.",
                nameof(products));
        }
    }
}
