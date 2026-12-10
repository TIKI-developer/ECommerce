namespace ECommerce.Core.Commands;

public interface ICommand<in TReceiver, out TResult>
{
    TResult Execute(TReceiver receiver);
}
