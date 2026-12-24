using ECommerce.Cli.Handlers;

namespace ECommerce.Cli.Core;

/// <summary>Сборка цепочки обработчиков ввода.</summary>
public static class CommandChain
{
    public static ShopCommandParser CreateParser() => new(HandlerChain.Build(
        new ProductInputHandler(),
        new OrderInputHandler(),
        new LoggingInputHandler(),
        new PersistenceInputHandler(),
        new InformationInputHandler()));
}
