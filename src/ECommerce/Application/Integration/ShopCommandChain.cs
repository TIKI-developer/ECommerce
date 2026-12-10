namespace ECommerce.Application.Integration;

public interface ICommandHandler
{
    bool TryCreate(string input, out IShopCommand? command);
}

public sealed class CommandChain
{
    private readonly IReadOnlyList<ICommandHandler> _handlers;

    public CommandChain(IEnumerable<ICommandHandler> handlers)
    {
        _handlers = handlers.ToArray();
    }

    public IShopCommand Create(string input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);

        foreach (var handler in _handlers)
        {
            if (handler.TryCreate(input, out var command))
            {
                return command!;
            }
        }

        throw new InvalidOperationException($"Неизвестная команда: {input.Split(' ', 2)[0]}");
    }
}
