namespace ECommerce.Application.Integration;

public sealed class LoggingCommandHandler : ICommandHandler
{
    public bool TryCreate(string input, out IShopCommand? command)
    {
        // Пути часто передаются в кавычках (особенно абсолютные пути с пробелами).
        // Используем тот же tokenizer, что и остальные команды, чтобы кавычки не
        // попадали в аргумент и не превращались в часть имени файла.
        var tokens = CommandArguments.Tokenize(input);
        command = null;
        if (tokens.Length == 0 || !tokens[0].Equals("set_logger", StringComparison.OrdinalIgnoreCase) &&
            !tokens[0].Equals("set_format", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (tokens[0].Equals("set_logger", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Length is < 2 or > 3)
            {
                throw new FormatException("Формат: set_logger <console|file|null> [имя-файла].");
            }

            command = new SetLoggerCommand(tokens[1], tokens.Length == 3 ? tokens[2] : null);
            return true;
        }

        if (tokens.Length != 2)
        {
            throw new FormatException("Формат: set_format <text|json|csv>.");
        }

        command = new SetFormatCommand(tokens[1]);
        return true;
    }
}

public sealed class SetLoggerCommand(string type, string? filePath) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SetLogger(type, filePath);
        return $"Логгер переключён: {type}";
    }
}

public sealed class SetFormatCommand(string format) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SetFormat(format);
        return $"Формат логирования переключён: {format}";
    }
}
