# Магазин и склад — работы №3–4

## Запуск

```
dotnet run --project src/ECommerce.Cli        # интерактивный режим (help — список команд)
dotnet run --project tests/ECommerce.Tests    # демонстрации работ №1–4
```

## Роли паттернов

```mermaid
flowchart LR
    U\[Ввод] --> T\[CommandLineTokenizer]
    T --> H1\[ProductInputHandler] --> H2\[OrderInputHandler] --> H3\[InformationInputHandler]
    H1 \& H2 \& H3 -->|создают| C\[IShopCommand]
    C --> F\[ShopFacade]
    F --> M\[ShopMediator]
    M --> W\[WarehouseRegistry / Warehouse]
    M --> O\[OrderManager / Order]
    O --> D\[DeliveryProxy → IDelivery]
    O -. Observer .-> OM\[OrderManager: статистика]
```

|Паттерн|Где|
|-|-|
|Facade|`ShopFacade` — единый вход, только делегирует|
|Mediator|`ShopMediator` — согласует склад, заказы и доставку|
|Command|`Application/Integration/Commands` — по классу на действие|
|Chain of Responsibility|`ECommerce.Cli/Handlers` — три обработчика по группам команд|

## Контракт

* Деньги: `Price` (decimal, RUB, округление до копеек). Во вводе — рубли.
* Масса: килограммы на единицу товара.
* Остаток: списывается при создании заказа, возвращается при отмене (один раз).
* Статусы: `Pending → Paid → Shipped → Delivered`; `Pending/Paid → Cancelled`.
* Отмена оплаченного заказа уменьшает оборот и снимает начисленный кэшбэк (учебный возврат).
* Цена строки фиксируется при создании заказа, итоговая сумма — при оплате.
* Пока заказ не отправлен и не отменён, его товары нельзя удалить или переместить.
* Заказы оформляются из основного склада `main`.
* Повторные оплата, отправка, доставка и отмена ничего не меняют.
* Неизвестная команда и неверные аргументы дают разные сообщения, операция не выполняется.
* История команд и undo (необязательное расширение) не реализуются.

## Демонстрации (`ThirdScenario`)

1. Товары → заказ со скидкой → оплата → смена цены и остатка → отправка → доставка.
2. Отказ по второй позиции без частичного списания, отмена оплаченного заказа, второй склад.
3. Неверный ввод, отсутствующие ID, недоступная доставка через `DeliveryProxy`.

## 


## Логирование (работа №4)

Язык C#, .NET 10. Команды: `set_logger <console|null>`, `set_logger file <имя>`, `set_format <text|json|csv>`, `status`.

```mermaid
flowchart LR
    F[ShopFacade: USER] --> P[LoggingProxy]
    E[ErrorHandler: ERROR] --> P
    O[OrderManager: ORDER] --> P
    W[Warehouse: WAREHOUSE] --> P
    PM[PriceManager: PRICE] --> P
    P -->|ILogFormatter| FM[Text / Json / Csv]
    P -->|ILogger| L[Console / File / Null]
```

| Требование | Где | Проверка (`FourthScenario`) |
|---|---|---|
| 5 категорий событий | см. схему | примеры 1–4 |
| Адаптер | `ILogFormatter`, три форматтера, `LogFormatterFactory` | примеры 2, 4 |
| Прокси | `LoggingProxy` | переключения в примерах 1–4 |
| Файл и его закрытие | `FileLogger : IDisposable`, `using` в `Program` | файл открывается с `FileShare.None` после `set_logger null` |
| Ошибка записи | прежняя цель логирования сохраняется | путь в несуществующий каталог |
| Строковое представление | `ToString`, `Parse`/`TryParse` у `Product`, `Order`, `Warehouse` | разбор строк |

Файл дополняется (append), кодировка UTF-8. В CSV символы `;` и переводы строк заменяются пробелами.
