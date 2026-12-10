namespace ECommerce.Core.Chain;

public static class HandlerChain
{
    public static Handler<TRequest, TResult> Build<TRequest, TResult>(
        params Handler<TRequest, TResult>[] handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        if (handlers.Length == 0)
        {
            throw new ArgumentException("Цепочка должна содержать хотя бы один обработчик.", nameof(handlers));
        }

        for (var index = 0; index < handlers.Length - 1; index++)
        {
            handlers[index].SetNext(handlers[index + 1]);
        }

        return handlers[0];
    }
}
