using ECommerce.Application.Integration;

namespace ECommerce.Cli.Core;

public sealed class ShopCommandParser(Handler<CommandLine, IShopCommand> head)
{
    private readonly Handler<CommandLine, IShopCommand> _head = head;

    public IShopCommand Parse(string input) => _head.Handle(CommandLineTokenizer.Tokenize(input));
}
