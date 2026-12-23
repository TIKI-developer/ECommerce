namespace ECommerce.Cli.Core;

public sealed record CommandLine(string Raw, IReadOnlyList<string> Tokens)
{
    public string Verb => Tokens.Count == 0 ? string.Empty : Tokens[0];
}
