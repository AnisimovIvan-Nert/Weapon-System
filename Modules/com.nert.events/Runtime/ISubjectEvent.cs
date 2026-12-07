namespace Nert.Events;

public interface ISubjectEvent
{
    SubjectId Target { get; }
}
