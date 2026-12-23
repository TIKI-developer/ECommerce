using ECommerce.Application;
using ECommerce.Application.Commands.Logging;
using ECommerce.Cli.Core;

namespace ECommerce.Cli.Handlers;

public sealed class LoggingInputHandler : ShopInputHandler
{
    private const string Usage = "set_logger <console|null> | set_logger file <имя> | set_format <text|json|csv>";

    protected override bool CanHandle(CommandLine request) => Verb(request) is "set_logger" or "set_format";

    protected override IShopCommand Process(CommandLine request)
    {
        var reader = new ArgumentReader(request, Usage, startIndex: 1);
        IShopCommand command = Verb(request) == "set_logger" ? ReadLogger(reader) : ReadFormat(reader);

        reader.EnsureEnd();
        return command;
    }

    private static SetLoggerCommand ReadLogger(ArgumentReader reader)
    {
        var type = reader.ReadString("тип").ToLowerInvariant();
        return type switch
        {
            "console" or "null" => new SetLoggerCommand(type, null),
            "file" => new SetLoggerCommand(type, reader.ReadString("имя файла")),
            _ => throw reader.Error($"неизвестный логгер '{type}'")
        };
    }

    private static SetFormatCommand ReadFormat(ArgumentReader reader)
    {
        var format = reader.ReadString("формат").ToLowerInvariant();
        return format is "text" or "json" or "csv"
            ? new SetFormatCommand(format)
            : throw reader.Error($"неизвестный формат '{format}'");
    }
}
