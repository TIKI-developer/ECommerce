using ECommerce.Cli.Core.Errors;
using System.Text;

namespace ECommerce.Cli.Core;

public static class CommandLineTokenizer
{
    public static CommandLine Tokenize(string raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var tokens = new List<string>();
        var token = new StringBuilder();
        var quoted = false;
        var tokenStarted = false;

        for (var index = 0; index < raw.Length; index++)
        {
            var character = raw[index];

            if (character == '\"')
            {
                quoted = !quoted;
                tokenStarted = true;
                continue;
            }

            if (character == '\\' && quoted && index + 1 < raw.Length && raw[index + 1] == '\"')
            {
                token.Append('\"');
                index++;
                continue;
            }

            if (char.IsWhiteSpace(character) && !quoted)
            {
                if (tokenStarted)
                {
                    tokens.Add(token.ToString());
                    token.Clear();
                    tokenStarted = false;
                }
                continue;
            }

            token.Append(character);
            tokenStarted = true;
        }

        if (quoted)
        {
            throw new InvalidCommandArgumentsException("Строка содержит незакрытую кавычку.");
        }

        if (tokenStarted)
        {
            tokens.Add(token.ToString());
        }

        return new CommandLine(raw, tokens);
    }
}
