using ECommerce.Application.ProductContext;
using ECommerce.Shared.ValueObjects;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using System.Collections;

namespace ECommerce.Application.WarehouseContext
{
    public class Warehouse : IEnumerable<Product>
    {
        private readonly List<Product> _products;
        private readonly int _maxSize;
        private ILogger _logger;

        public IReadOnlyList<Product> Products =>
            _products.Select(product => product.Clone()).ToList();
        public int CurrentSize => _products.Count;
        public int MaxSize => _maxSize;
        public int Count => _products.Count;

        private Warehouse(ICollection<Product> products, int maxSize, ILogger? logger = null)
        {
            ValidateProducts(products, maxSize);
            _products = [.. products.Select(product => product.Clone())];
            _maxSize = maxSize;
            _logger = logger ?? new ConsoleLogger();
        }

        private Warehouse(Warehouse other)
        {
            ArgumentNullException.ThrowIfNull(other);

            _maxSize = other.MaxSize;
            _products = [.. other._products.Select(product => product.Clone())];
            _logger = other._logger;
        }

        public static Warehouse Create(ICollection<Product> products, int maxSize, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(products);
            return new Warehouse(products, maxSize, logger);
        }

        internal void SetLogger(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            _logger = logger;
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
            _logger.Log(LogEvent.Info("WAREHOUSE", $"Product received: {product}"));
        }

        public void RemoveById(ProductId id)
        {
            var product = _products.FirstOrDefault(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");

            _products.Remove(product);
            _logger.Log(LogEvent.Info("WAREHOUSE", $"Product removed: {product}"));
        }

        public void RemoveByIndex(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, CurrentSize);

            var product = _products[index];
            _products.RemoveAt(index);
            _logger.Log(LogEvent.Info("WAREHOUSE", $"Product removed: {product}"));
        }

        public Product FindById(ProductId id)
        {
            var product = _products.FirstOrDefault(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");

            return product;
        }

        public ICollection<Product> FindByCategory(ProductCategory category)
        {
            var products = _products
                .Where(product => product.Category == category)
                .Select(product => product.Clone())
                .ToList();

            return products;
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

        public Product Begin()
        {
            return _products.FirstOrDefault()?.Clone()
                ?? throw new InvalidOperationException("Нельзя получить первый товар пустого склада.");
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
            _logger.Log(LogEvent.Info("WAREHOUSE", $"Product moved: {product}"));
        }

        public Product End()
        {
            return _products.LastOrDefault()?.Clone()
                ?? throw new InvalidOperationException("Нельзя получить последний товар пустого склада.");
        }

        public Warehouse Clone()
        {
            return new Warehouse(this);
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

        public override string ToString() =>
            $"{GetType().Name}\n" +
            $"CurrentSize: {CurrentSize}\n" +
            $"MaxSize: {MaxSize}\n";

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
}
