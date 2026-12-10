namespace ECommerce.Core.Interfaces
{
    public interface IObservableCustom<T> where T : IEvent
    {
        void Subscribe(IObserverCustom<T> observer);
        void Unsubscribe(IObserverCustom<T> observer);
        void Notify(T @event);
    }
}
