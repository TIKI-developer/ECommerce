using ECommerce.Core.Chain;
using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class ShopCommandParser
{
    private readonly Handler<CommandLine, IShopCommand> _head;

    public ShopCommandParser(Handler<CommandLine, IShopCommand> head)
    {
        _head = head;
    }

    public IShopCommand Parse(string input) => _head.Handle(CommandLineTokenizer.Tokenize(input));
}
