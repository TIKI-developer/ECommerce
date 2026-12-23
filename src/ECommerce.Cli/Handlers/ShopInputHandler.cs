using ECommerce.Application.Integration;
using ECommerce.Cli.Core;
using ECommerce.Cli.Core.Errors;

namespace ECommerce.Cli.Handlers;

public abstract class ShopInputHandler : Handler<CommandLine, IShopCommand>
{
    protected override IShopCommand OnUnhandled(CommandLine request) =>
        throw new UnknownCommandException(request.Verb);

    /// <summary>Пара "глагол объект" в нижнем регистре, например "add product".</summary>
    protected static string Action(CommandLine request) =>
        string.Join(' ', request.Tokens.Take(2)).ToLowerInvariant();

    protected static string Verb(CommandLine request) => request.Verb.ToLowerInvariant();
}
