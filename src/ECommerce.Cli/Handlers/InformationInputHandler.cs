using ECommerce.Application;
using ECommerce.Application.Commands.Information;
using ECommerce.Cli.Core;

namespace ECommerce.Cli.Handlers;

public sealed class InformationInputHandler : ShopInputHandler
{
    private const string Usage = "help | status | show products|orders|statistics|settings | show warehouse <имя>";

    protected override bool CanHandle(CommandLine request) => Verb(request) is "help" or "show" or "status";

    protected override IShopCommand Process(CommandLine request)
    {
        var isSingleWord = Verb(request) is "help" or "status";
        var reader = new ArgumentReader(request, Usage, startIndex: isSingleWord ? 1 : 2);
        IShopCommand command = Action(request) switch
        {
            _ when Verb(request) == "help" => new HelpCommand(),
            _ when Verb(request) == "status" => new StatusCommand(),
            "show products" => new ShowProductsCommand(WarehouseRegistry.MainName),
            "show warehouse" => new ShowProductsCommand(reader.ReadString("имя")),
            "show orders" => new ShowOrdersCommand(),
            "show statistics" => new ShowStatisticsCommand(),
            "show settings" => new ShowSettingsCommand(),
            _ => throw reader.Error("неизвестный вариант команды")
        };

        reader.EnsureEnd();
        return command;
    }
}
