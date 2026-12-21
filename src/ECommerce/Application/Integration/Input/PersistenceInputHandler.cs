using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class PersistenceInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) =>
        request.Verb.Equals("save", StringComparison.OrdinalIgnoreCase) ||
        request.Verb.Equals("load", StringComparison.OrdinalIgnoreCase);

    protected override IShopCommand Process(CommandLine request)
    {
        if (request.Tokens.Count != 2 || string.IsNullOrWhiteSpace(request.Tokens[1]))
        {
            throw Invalid(request, $"{request.Verb.ToLowerInvariant()} <filename>");
        }

        return request.Verb.Equals("save", StringComparison.OrdinalIgnoreCase)
            ? new SaveShopCommand(request.Tokens[1])
            : new LoadShopCommand(request.Tokens[1]);
    }
}
