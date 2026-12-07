namespace Nert.Events;

public readonly record struct SubjectDestroyedEvent(SubjectId Target) : ISubjectEvent;
