using ECommerce.Cli.Core.Errors;

namespace ECommerce.Cli.Core;

public abstract class Handler<TRequest, TResult>
{
    protected Handler<TRequest, TResult>? Next { get; private set; }

    public Handler<TRequest, TResult> SetNext(Handler<TRequest, TResult> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        Next = next;
        return next;
    }

    public TResult Handle(TRequest request)
    {
        if (CanHandle(request))
        {
            return Process(request);
        }

        return Next is null ? OnUnhandled(request) : Next.Handle(request);
    }

    protected abstract bool CanHandle(TRequest request);
    protected abstract TResult Process(TRequest request);

    protected virtual TResult OnUnhandled(TRequest request) =>
        throw new UnhandledRequestException(request!);
}
