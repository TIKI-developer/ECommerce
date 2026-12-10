using System.Globalization;
using ECommerce.Core.Errors;

namespace ECommerce.Core.Parsing;

public sealed class ArgumentReader
{
    private readonly IReadOnlyList<string> _tokens;
    private readonly string _command;
    private int _index;

    public ArgumentReader(CommandLine commandLine, int startIndex = 0)
    {
        _tokens = commandLine.Tokens;
        _command = commandLine.Verb;
        _index = startIndex;
    }

    public int Position => _index;
    public bool HasNext => _index < _tokens.Count;

    public string ReadString(string name)
    {
        if (!HasNext)
        {
            throw Invalid(name, "строка");
        }

        return _tokens[_index++];
    }

    public int ReadInt(string name)
    {
        var value = ReadString(name);
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            throw Invalid(name, "целое число");
        }

        return result;
    }

    public decimal ReadDecimal(string name)
    {
        var value = ReadString(name);
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            throw Invalid(name, "десятичное число");
        }

        return result;
    }

    public void EnsureEnd(string usage)
    {
        if (HasNext)
        {
            throw new InvalidCommandArgumentsException(_command, usage, $"лишний аргумент '{_tokens[_index]}'");
        }
    }

    private InvalidCommandArgumentsException Invalid(string name, string expected) =>
        new(_command, $"... <{name}>", $"аргумент {name} должен быть {expected}");
}
