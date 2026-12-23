using System.Globalization;
using ECommerce.Cli.Core.Errors;

namespace ECommerce.Cli.Core;

/// <summary>Последовательное чтение и проверка аргументов известной команды.</summary>
public sealed class ArgumentReader(CommandLine commandLine, string usage, int startIndex)
{
    private int _index = startIndex;

    public bool HasNext => _index < commandLine.Tokens.Count;

    public string ReadString(string name)
    {
        if (!HasNext)
        {
            throw Error($"не указан аргумент <{name}>");
        }

        return commandLine.Tokens[_index++];
    }

    public int ReadInt(string name) => ParseInt(ReadString(name), name);

    public int ReadPositiveInt(string name) => ParsePositiveInt(ReadString(name), name);

    public decimal ReadNonNegativeDecimal(string name) => ParseNonNegativeDecimal(ReadString(name), name);

    public int ParseInt(string value, string name) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Error($"<{name}> должен быть целым числом");

    public int ParsePositiveInt(string value, string name)
    {
        var result = ParseInt(value, name);
        return result > 0 ? result : throw Error($"<{name}> должен быть больше нуля");
    }

    public decimal ParseNonNegativeDecimal(string value, string name) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Error($"<{name}> должен быть неотрицательным числом с точкой");

    public void EnsureEnd()
    {
        if (HasNext)
        {
            throw Error($"лишний аргумент '{commandLine.Tokens[_index]}'");
        }
    }

    public InvalidCommandArgumentsException Error(string detail) => new(commandLine.Verb, usage, detail);
}
