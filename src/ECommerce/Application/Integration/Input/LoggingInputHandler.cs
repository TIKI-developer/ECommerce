using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class LoggingInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) => request.Verb.Equals("set_logger", StringComparison.OrdinalIgnoreCase) ||
        request.Verb.Equals("set_format", StringComparison.OrdinalIgnoreCase);

    protected override IShopCommand Process(CommandLine request)
    {
        if (request.Verb.Equals("set_logger", StringComparison.OrdinalIgnoreCase))
        {
            if (request.Tokens.Count is < 2 or > 3)
            {
                throw Invalid(request, "set_logger <console|file|null> [path]");
            }

            var type = request.Tokens[1].ToLowerInvariant();
            if (type is not ("console" or "file" or "null"))
            {
                throw Invalid(request, "set_logger <console|file|null> [path]");
            }

            if (type == "file" && request.Tokens.Count != 3 || type != "file" && request.Tokens.Count != 2)
            {
                throw Invalid(request, "set_logger <console|file|null> [path]");
            }

            return new SetLoggerCommand(type, request.Tokens.Count == 3 ? request.Tokens[2] : null);
        }

        if (request.Tokens.Count != 2 || request.Tokens[1].ToLowerInvariant() is not ("text" or "json" or "csv"))
        {
            throw Invalid(request, "set_format <text|json|csv>");
        }

        return new SetFormatCommand(request.Tokens[1]);
    }
}
