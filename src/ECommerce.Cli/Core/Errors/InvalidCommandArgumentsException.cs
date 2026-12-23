namespace ECommerce.Cli.Core.Errors;

public sealed class InvalidCommandArgumentsException : InputException
{
    public InvalidCommandArgumentsException(string message) : base(message) { }

    public InvalidCommandArgumentsException(string command, string usage, string? detail = null)
        : base($"Неверные аргументы команды '{command}'. Формат: {usage}" +
               (string.IsNullOrWhiteSpace(detail) ? string.Empty : $" Причина: {detail}"))
    { }
}
