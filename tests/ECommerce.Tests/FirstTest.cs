using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Application.WarehouseContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Tests
{
    internal class FirstTest : Test
    {
        public override void Run()
        {
            Console.WriteLine("=== Сценарий 1: товары, склад и фабрики ===\n");

            Console.WriteLine("--- 1. Создание склада ---");
            Console.WriteLine("Создаём склад вместимостью 100 товаров.");

            var warehouse = Warehouse.Create([], 100);

            Console.WriteLine("\n--- 2. Создание фабрик ---");
            Console.WriteLine("Создаём фабрики для шести типов товаров.");

            var smartphoneFactory = new SmartphoneFactory();
            var laptopFactory = new LaptopFactory();
            var tShirtFactory = new TShirtFactory();
            var jacketFactory = new JacketFactory();
            var milkFactory = new MilkFactory();
            var breadFactory = new BreadFactory();

            Console.WriteLine("Созданы фабрики смартфонов, ноутбуков, футболок,");
            Console.WriteLine("курток, молока и хлеба.");

            Console.WriteLine("\n--- 3. Создание товаров ---");
            Console.WriteLine("Каждая фабрика отвечает за создание своего типа товара.");

            var iphone = smartphoneFactory.CreateProduct(new CreateProductDto
            {
                Name = "iPhone 18 Pro Max",
                Price = Price.Create(120000),
                Quantity = Quantity.Create(100),
                Weight = Weight.Create(249, WeightMeasure.Gram),
                StorageGb = 256,
                ScreenSizeInches = 6.7m,
                BatteryCapacityMah = 4800
            });

            var samsung = smartphoneFactory.CreateProduct(new CreateProductDto
            {
                Name = "Samsung Galaxy S26",
                Price = Price.Create(95000),
                Quantity = Quantity.Create(50),
                Weight = Weight.Create(220, WeightMeasure.Gram)
            });

            var laptop = laptopFactory.CreateProduct(new CreateProductDto
            {
                Name = "MacBook Pro",
                Price = Price.Create(250000),
                Quantity = Quantity.Create(15),
                Weight = Weight.Create(2, WeightMeasure.Kilogram),
                RamGb = 32,
                StorageGb = 1024
            });

            var gamingLaptop = laptopFactory.CreateProduct(new CreateProductDto
            {
                Name = "ASUS ROG",
                Price = Price.Create(180000),
                Quantity = Quantity.Create(8),
                Weight = Weight.Create(3, WeightMeasure.Kilogram)
            });

            var tShirt = tShirtFactory.CreateProduct(new CreateProductDto
            {
                Name = "Футболка белая",
                Price = Price.Create(1500),
                Quantity = Quantity.Create(200),
                Weight = Weight.Create(180, WeightMeasure.Gram),
                Size = "L",
                Material = "Хлопок",
                Color = "Белый",
                SleeveType = "Короткий"
            });

            var hoodie = tShirtFactory.CreateProduct(new CreateProductDto
            {
                Name = "Футболка чёрная",
                Price = Price.Create(1700),
                Quantity = Quantity.Create(150),
                Weight = Weight.Create(200, WeightMeasure.Gram)
            });

            var jacket = jacketFactory.CreateProduct(new CreateProductDto
            {
                Name = "Зимняя куртка",
                Price = Price.Create(12000),
                Quantity = Quantity.Create(10),
                Weight = Weight.Create(3, WeightMeasure.Kilogram),
                Size = "L",
                Material = "Шерсть",
                Color = "Синий",
                IsWaterproof = true,
                WarmthLevel = 5
            });

            var raincoat = jacketFactory.CreateProduct(new CreateProductDto
            {
                Name = "Дождевик",
                Price = Price.Create(4500),
                Quantity = Quantity.Create(25),
                Weight = Weight.Create(800, WeightMeasure.Gram)
            });

            var milk = milkFactory.CreateProduct(new CreateProductDto
            {
                Name = "Молоко 3.2%",
                Price = Price.Create(100),
                Quantity = Quantity.Create(300),
                Weight = Weight.Create(1, WeightMeasure.Kilogram),
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                FatPercentage = 3.2m
            });

            var lactoseFreeMilk = milkFactory.CreateProduct(new CreateProductDto
            {
                Name = "Молоко безлактозное",
                Price = Price.Create(150),
                Quantity = Quantity.Create(100),
                Weight = Weight.Create(1, WeightMeasure.Kilogram)
            });

            var bread = breadFactory.CreateProduct(new CreateProductDto
            {
                Name = "Белый хлеб",
                Price = Price.Create(60),
                Quantity = Quantity.Create(100),
                Weight = Weight.Create(400, WeightMeasure.Gram),
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                ContainsGluten = true
            });

            var ryeBread = breadFactory.CreateProduct(new CreateProductDto
            {
                Name = "Ржаной хлеб",
                Price = Price.Create(75),
                Quantity = Quantity.Create(80),
                Weight = Weight.Create(500, WeightMeasure.Gram)
            });

            Console.WriteLine("Создано 12 товаров: по два смартфона, ноутбука,");
            Console.WriteLine("футболки, куртки, вида молока и хлеба.");

            Console.WriteLine("\n--- 4. Добавление товаров на склад ---");
            Console.WriteLine("Добавляем все товары на склад.");

            Product[] products =
            [
                iphone,
            samsung,
            laptop,
            gamingLaptop,
            tShirt,
            hoodie,
            jacket,
            raincoat,
            milk,
            lactoseFreeMilk,
            bread,
            ryeBread
            ];

            foreach (var product in products)
            {
                warehouse.AddProduct(product);
                Console.WriteLine(
                    $"Добавлен товар: {product.Name}; ID: {product.Id}; " +
                    $"категория: {product.Category}; цена: {product.Price}; " +
                    $"остаток: {product.Quantity}.");
            }

            var warehouseIphone = warehouse.FindById(iphone.Id);
            iphone.Quantity.Decrement(1);
            Console.WriteLine(
                $"\nПосле изменения исходного товара: у исходного объекта количество={iphone.Quantity}, " +
                $"на складе количество={warehouseIphone.Quantity}.");

            Console.WriteLine("\nСостояние склада после добавления товаров:");
            Console.WriteLine(warehouse);

            Console.WriteLine("\n--- 5. Перебор товаров ---");
            Console.WriteLine("Перебираем склад через foreach и общий тип Product.");

            foreach (var product in warehouse)
            {
                Console.WriteLine(
                    $"ID: {product.Id} | {product.Name} | " +
                    $"Категория: {product.Category} | " +
                    $"Цена: {product.Price} | Количество: {product.Quantity}");
            }

            Console.WriteLine("\n--- 6. Поиск и изменение товара ---");
            Console.WriteLine($"Находим смартфон по ID: {iphone.Id}.");

            var foundProduct = warehouse.FindById(iphone.Id);

            if (foundProduct is not null)
            {
                Console.WriteLine("Товар найден:");
                Console.WriteLine(foundProduct);

                Console.WriteLine("\nУменьшаем остаток смартфона на 3 единицы.");
                Console.WriteLine($"Количество до изменения: {foundProduct.Quantity}.");

                foundProduct.Quantity.Decrement(3);

                Console.WriteLine($"Количество после изменения: {foundProduct.Quantity}.");

                Console.WriteLine("\nИзменяем цену смартфона со 120000 на 115000.");
                foundProduct.SetPrice(Price.Create(115000));

                Console.WriteLine("Новое состояние товара:");
                Console.WriteLine(foundProduct);
            }

            Console.WriteLine("\n--- 7. Фильтрация товаров ---");
            Console.WriteLine("Ищем все товары категории электроники.");

            foreach (var product in warehouse.FindByCategory(ProductCategory.Electronics))
            {
                Console.WriteLine($"{product.Id}: {product.Name} — {product.Price}");
            }

            Console.WriteLine("\nИщем товары стоимостью от 1500 до 2000 рублей.");

            foreach (var product in warehouse.FindByPrice(Price.Create(1500), Price.Create(2000)))
            {
                Console.WriteLine($"{product.Id}: {product.Name} — {product.Price}");
            }

            Console.WriteLine("\n--- 8. Глубокое копирование склада ---");
            Console.WriteLine("Создаём копию склада вместе со всеми товарами.");

            var copiedWarehouse = warehouse.Clone();
            var sameWarehouse = warehouse;

            Console.WriteLine("Копия склада создана.");
            Console.WriteLine($"Присваивание переменной сохраняет ту же ссылку: {ReferenceEquals(warehouse, sameWarehouse)}.");
            Console.WriteLine($"Clone создаёт независимый склад: {!ReferenceEquals(warehouse, copiedWarehouse)}.");
            Console.WriteLine("Меняем количество футболок только в копии.");

            var copiedTShirt = copiedWarehouse.FindById(tShirt.Id);

            if (copiedTShirt is not null)
            {
                Console.WriteLine($"Количество в копии до изменения: {copiedTShirt.Quantity}.");

                copiedTShirt.Quantity.Decrement(10);

                Console.WriteLine($"Количество в копии после изменения: {copiedTShirt.Quantity}.");
            }

            var originalTShirt = warehouse.FindById(tShirt.Id);

            if (originalTShirt is not null)
            {
                Console.WriteLine(
                    $"Количество в исходном складе осталось прежним: {originalTShirt.Quantity}.");
            }

            Console.WriteLine("\nКопия и исходный склад содержат независимые товары.");

            Console.WriteLine("\n--- 9. Перемещение товара между складами ---");
            Console.WriteLine("Создаём второй склад вместимостью 20 товаров.");

            var secondWarehouse = Warehouse.Create([], 20);

            Console.WriteLine($"Перемещаем товар '{bread.Name}' во второй склад.");
            warehouse.TransferTo(bread.Id, secondWarehouse);

            Console.WriteLine("\nСостояние первого склада после перемещения:");
            Console.WriteLine(warehouse);

            Console.WriteLine("\nСостояние второго склада после перемещения:");
            Console.WriteLine(secondWarehouse);

            var fullWarehouse = Warehouse.Create([samsung], 1);
            try
            {
                warehouse.TransferTo(laptop.Id, fullWarehouse);
            }
            catch (InvalidOperationException exception)
            {
                Console.WriteLine($"Перенос в заполненный склад отклонён: {exception.Message}");
            }

            Console.WriteLine("\n--- 10. Удаление товаров ---");
            Console.WriteLine($"Удаляем товар '{ryeBread.Name}' по ID: {ryeBread.Id}.");

            warehouse.RemoveById(ryeBread.Id);

            Console.WriteLine("\nУдаляем товар по индексу 0.");

            if (warehouse.Count > 0)
            {
                Console.WriteLine($"Удаляемый товар: {warehouse.ElementAt(0).Name}.");
                warehouse.RemoveByIndex(0);
                Console.WriteLine("Товар по индексу 0 удалён.");
            }


            Console.WriteLine("\n--- 11. Безопасное удаление и ошибки ---");
            try
            {
                warehouse.RemoveById(ProductId.Create());
            }
            catch (KeyNotFoundException exception)
            {
                Console.WriteLine($"Удаление отсутствующего товара отклонено: {exception.Message}");
            }

            try
            {
                warehouse.RemoveByIndex(-1);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Удаление по неверному индексу отклонено: {exception.Message}");
            }

            Console.WriteLine("\n--- 12. Проверка лимита, дубликатов и пустого обхода ---");
            var limitedWarehouse = Warehouse.Create([], 1);
            limitedWarehouse.AddProduct(samsung);

            try
            {
                limitedWarehouse.AddProduct(samsung);
            }
            catch (InvalidOperationException exception)
            {
                Console.WriteLine($"Добавление дубликата отклонено: {exception.Message}");
            }

            try
            {
                limitedWarehouse.AddProduct(laptop);
            }
            catch (InvalidOperationException exception)
            {
                Console.WriteLine($"Добавление сверх лимита отклонено: {exception.Message}");
            }

            var emptyWarehouse = Warehouse.Create([], 1);
            var emptyCount = emptyWarehouse.Count();
            Console.WriteLine($"Пустой обход склада завершён, товаров найдено: {emptyCount}.");

            Console.WriteLine("\n--- 13. Проверка валидации атрибутов ---");
            try
            {
                Price.Create(-1);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Отрицательная цена отклонена: {exception.Message}");
            }

            try
            {
                Quantity.Create(-1);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Отрицательное количество отклонено: {exception.Message}");
            }

            try
            {
                Weight.Create(-1, WeightMeasure.Kilogram);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Отрицательный вес отклонён: {exception.Message}");
            }

            Console.WriteLine("\n=== Сценарий завершён ===");
        }
    }
}
