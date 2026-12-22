using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Application.WarehouseContext;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Tests
{
    internal class FirstScenario : Scenario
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

            var iphone = smartphoneFactory.CreateProduct(new CreateSmartphoneDto
            {
                Name = "iPhone 18 Pro Max",
                Price = Price.Create(120000),
                Quantity = Quantity.Create(100),
                Weight = Weight.FromGrams(249),
                StorageGb = 256,
                ScreenSizeInches = 6.7m,
                BatteryCapacityMah = 4800,
                WarrantyMonths = 24,
                PowerConsumptionWatts = 40
            });

            var samsung = smartphoneFactory.CreateProduct(new CreateSmartphoneDto
            {
                Name = "Samsung Galaxy S26",
                Price = Price.Create(95000),
                Quantity = Quantity.Create(50),
                Weight = Weight.FromGrams(220),
                StorageGb = 128,
                ScreenSizeInches = 6.7m,
                BatteryCapacityMah = 5500,
                WarrantyMonths = 12,
                PowerConsumptionWatts = 50
            });

            var laptop = laptopFactory.CreateProduct(new CreateLaptopDto
            {
                Name = "MacBook Pro",
                Price = Price.Create(250000),
                Quantity = Quantity.Create(15),
                Weight = Weight.FromKilograms(2),
                RamGb = 32,
                StorageGb = 1024,
                WarrantyMonths = 12,
                PowerConsumptionWatts = 80,
                ScreenSizeInches = 15.6f
            });

            var gamingLaptop = laptopFactory.CreateProduct(new CreateLaptopDto
            {
                Name = "ASUS ROG",
                Price = Price.Create(180000),
                Quantity = Quantity.Create(8),
                Weight = Weight.FromKilograms(3),
                RamGb = 32,
                StorageGb = 1024,
                ScreenSizeInches = 24f,
                PowerConsumptionWatts = 100,
                WarrantyMonths = 12
            });

            var tShirt = tShirtFactory.CreateProduct(new CreateTShirtDto
            {
                Name = "Футболка белая",
                Price = Price.Create(1500),
                Quantity = Quantity.Create(200),
                Weight = Weight.FromGrams(180),
                Size = "L",
                Material = "Хлопок",
                Color = "Белый",
                SleeveType = "Короткий"
            });

            var hoodie = tShirtFactory.CreateProduct(new CreateTShirtDto
            {
                Name = "Футболка чёрная",
                Price = Price.Create(1700),
                Quantity = Quantity.Create(150),
                Weight = Weight.FromGrams(200),
                Size = "M",
                Material = "Cotton",
                Color = "Black",
                SleeveType = "Short"
            });

            var jacket = jacketFactory.CreateProduct(new CreateJacketDto
            {
                Name = "Зимняя куртка",
                Price = Price.Create(12000),
                Quantity = Quantity.Create(10),
                Weight = Weight.FromKilograms(3),
                Size = "L",
                Material = "Шерсть",
                Color = "Синий",
                IsWaterproof = true,
                WarmthLevel = 5
            });

            var raincoat = jacketFactory.CreateProduct(new CreateJacketDto
            {
                Name = "Дождевик",
                Price = Price.Create(4500),
                Quantity = Quantity.Create(25),
                Weight = Weight.FromGrams(800),
                Size = "XL",
                Material = "Synthetic",
                Color = "Yellow",
                IsWaterproof = true,
                WarmthLevel = 3
            });

            var milk = milkFactory.CreateProduct(new CreateMilkDto
            {
                Name = "Молоко 3.2%",
                Price = Price.Create(100),
                Quantity = Quantity.Create(300),
                Weight = Weight.FromKilograms(1),
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                FatPercentage = 3.2m,
                IsLactoseFree = false,
                RequiresRefrigeration = true 
            });

            var lactoseFreeMilk = milkFactory.CreateProduct(new CreateMilkDto
            {
                Name = "Молоко безлактозное",
                Price = Price.Create(150),
                Quantity = Quantity.Create(100),
                Weight = Weight.FromKilograms(1),
                IsLactoseFree = true,
                FatPercentage = 2,
                RequiresRefrigeration = true,
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1))
            });

            var bread = breadFactory.CreateProduct(new CreateBreadDto
            {
                Name = "Белый хлеб",
                Price = Price.Create(60),
                Quantity = Quantity.Create(100),
                Weight = Weight.FromGrams(400),
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                ContainsGluten = true,
                RequiresRefrigeration = false
            });

            var ryeBread = breadFactory.CreateProduct(new CreateBreadDto
            {
                Name = "Ржаной хлеб",
                Price = Price.Create(75),
                Quantity = Quantity.Create(80),
                Weight = Weight.FromGrams(500),
                ContainsGluten = true,
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                RequiresRefrigeration = false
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
                    $"цена: {product.Price}; остаток: {product.Quantity}.");
            }

            var warehouseIphone = warehouse.FindById(iphone.Id)
                ?? throw new InvalidOperationException("Добавленный товар не найден на складе.");
            iphone.DecreaseQuantity(1);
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
                    $"Цена: {product.Price} | Количество: {product.Quantity}");
            }

            Console.WriteLine("\nПроверяем независимость двух обходов:");
            using var firstEnumerator = warehouse.GetEnumerator();
            using var secondEnumerator = warehouse.GetEnumerator();
            if (firstEnumerator.MoveNext() && secondEnumerator.MoveNext())
            {
                var firstProductId = firstEnumerator.Current.Id;
                firstEnumerator.MoveNext();
                Console.WriteLine(
                    $"После продвижения первого обхода второй всё ещё на товаре " +
                    $"{secondEnumerator.Current.Id}: {secondEnumerator.Current.Id == firstProductId}.");
                secondEnumerator.MoveNext();
                Console.WriteLine(
                    $"Оба обхода независимо достигли следующего товара: " +
                    $"{firstEnumerator.Current.Id == secondEnumerator.Current.Id}.");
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

                foundProduct.DecreaseQuantity(3);

                Console.WriteLine($"Количество после изменения: {foundProduct.Quantity}.");

                Console.WriteLine("\nИзменяем цену смартфона со 120000 на 115000.");
                foundProduct.SetPrice(Price.Create(115000));
                warehouse.UpdateProduct(foundProduct);

                Console.WriteLine("Изменения сохранены в склад явным вызовом UpdateProduct.");
                Console.WriteLine("Новое состояние товара:");
                Console.WriteLine(foundProduct);
            }

            Console.WriteLine("\n--- 7. Фильтрация товаров ---");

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

                copiedTShirt.DecreaseQuantity(10);
                copiedWarehouse.UpdateProduct(copiedTShirt);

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
            Console.WriteLine(
                $"Поиск отсутствующего товара возвращает null: " +
                $"{warehouse.FindById(ProductId.Create()) is null}.");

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
            Console.WriteLine(
                $"Цена 1.005 округляется до {Price.Create(1.005m)} " +
                "(два знака, середина от нуля)."
            );

            try
            {
                Price.Create(-0.001m);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Отрицательная цена, даже меньше копейки, отклонена: {exception.Message}");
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
                Weight.FromKilograms(-1);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Console.WriteLine($"Отрицательный вес отклонён: {exception.Message}");
            }

            Console.WriteLine("\n=== Сценарий завершён ===");
        }
    }
}
