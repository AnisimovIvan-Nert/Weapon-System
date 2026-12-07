namespace Nert.Events;

public interface IEventReceiver
{
    void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent;
}
