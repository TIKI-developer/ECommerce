using ECommerce.Application.Integration;
using ECommerce.Core.Chain;
using ECommerce.Core.Errors;
using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public abstract class ShopInputHandler : Handler<CommandLine, IShopCommand>
{
    protected override IShopCommand OnUnhandled(CommandLine request) =>
        throw new UnknownCommandException(request.Verb);

    protected static InvalidCommandArgumentsException Invalid(CommandLine request, string usage, string? detail = null) =>
        new(request.Verb, usage, detail);

    protected static void EnsureVerb(CommandLine request, string expected)
    {
        if (!request.Verb.Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid(request, expected);
        }
    }
}
