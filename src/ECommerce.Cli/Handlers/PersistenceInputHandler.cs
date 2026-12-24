using ECommerce.Application;
using ECommerce.Application.Commands;
using ECommerce.Cli.Core;

namespace ECommerce.Cli.Handlers;

public sealed class PersistenceInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) =>
        request.Verb.Equals("save", StringComparison.OrdinalIgnoreCase) ||
        request.Verb.Equals("load", StringComparison.OrdinalIgnoreCase);

    protected override IShopCommand Process(CommandLine request)
    {
        if (request.Tokens.Count != 2 || string.IsNullOrWhiteSpace(request.Tokens[1]))
        {
            throw new ArgumentException(
                $"Неверный формат команды. Использование: {request.Verb.ToLowerInvariant()} <filename>");
        }

        return request.Verb.Equals("save", StringComparison.OrdinalIgnoreCase)
            ? new SaveShopCommand(request.Tokens[1])
            : new LoadShopCommand(request.Tokens[1]);
    }
}
