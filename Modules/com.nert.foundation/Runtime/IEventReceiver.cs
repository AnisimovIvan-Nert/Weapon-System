namespace Nert.Foundation;

public interface IEventReceiver
{
    void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent;
}
