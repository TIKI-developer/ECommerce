namespace ECommerce.Application.Commands.Information;

public sealed class HelpCommand : IShopCommand
{
    public string Execute(ShopFacade facade) =>
        """
        Товары и склады:
          add product <smartphone|laptop|tshirt|jacket|milk|bread> "<название>" <цена> <количество> <вес>
          change price <productId> <цена>
          change quantity <productId> <дельта>
          remove product <productId>
          add warehouse <имя> <вместимость>
          transfer product <productId> <склад>

        Заказы:
          create order "<клиент>" <productId>:<кол-во>... <courier|post|pickup> [регион] [акции]
              акции: percent:<0-100> cashback:<0-100> free-delivery
          confirm payment <orderId>
          ship order <orderId>
          deliver order <orderId>
          cancel order <orderId>

        Сохранение состояния:
          save <filename>
          load <filename>

        Логирование:
          set_logger <console|null>
          set_logger file <имя файла>
          set_format <text|json|csv>
          status

        Просмотр:
          show products
          show warehouse <имя>
          show orders
          show statistics
          show settings
          help, exit

        Цена в рублях (например 1000.50), вес одной единицы в килограммах (например 0.2).
        Характеристики категории (гарантия, размер, жирность и т.п.) берутся по умолчанию.
        Ошибки: неизвестная команда и неверные аргументы выводятся разными сообщениями.
        """;
}
