using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class InformationInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) => request.Verb.ToLowerInvariant() is "help" or "show" or "undo";

    protected override IShopCommand Process(CommandLine request)
    {
        if (request.Verb.Equals("undo", StringComparison.OrdinalIgnoreCase) && request.Tokens.Count == 1)
        {
            return new UndoCommand();
        }

        if (request.Verb.Equals("help", StringComparison.OrdinalIgnoreCase) && request.Tokens.Count == 1)
        {
            return new HelpCommand();
        }

        if (request.Verb.Equals("show", StringComparison.OrdinalIgnoreCase) && request.Tokens.Count == 3 &&
            request.Tokens[1].Equals("warehouse", StringComparison.OrdinalIgnoreCase))
        {
            return new ShowProductsCommand(request.Tokens[2]);
        }

        if (request.Verb.Equals("show", StringComparison.OrdinalIgnoreCase) && request.Tokens.Count == 2)
        {
            return request.Tokens[1].ToLowerInvariant() switch
            {
                "products" or "warehouse" => new ShowProductsCommand(),
                "orders" => new ShowOrdersCommand(),
                "statistics" => new ShowStatisticsCommand(),
                "settings" => new ShowSettingsCommand(),
                _ => throw Invalid(request, "show products|warehouse|orders|statistics|settings")
            };
        }

        throw Invalid(request, "undo | help | show products|warehouse|orders|statistics|settings");
    }
}
