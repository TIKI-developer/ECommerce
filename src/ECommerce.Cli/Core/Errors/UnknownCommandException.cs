namespace ECommerce.Cli.Core.Errors;

public sealed class UnknownCommandException : InputException
{
    public UnknownCommandException(string verb)
        : base($"Неизвестная команда '{verb}'. Введите help для списка команд.") { }
}
