namespace ECommerce.Core.Interfaces
{
    public interface IObserverCustom<T> where T : IEvent
    {
        void OnEvent(T @event);
    }
}
