namespace Nert.Events;

public interface IEventHandler<TEvent>
    where TEvent : struct, ISubjectEvent
{
    void Handle(Revision revision, in TEvent @event);
}
