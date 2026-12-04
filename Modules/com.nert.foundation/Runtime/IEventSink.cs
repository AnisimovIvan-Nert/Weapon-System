namespace Nert.Foundation;

public interface IEventSink
{
    void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent;
}
