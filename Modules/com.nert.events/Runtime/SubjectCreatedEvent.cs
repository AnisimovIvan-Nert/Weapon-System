namespace Nert.Events;

public readonly record struct SubjectCreatedEvent(SubjectId Target) : ISubjectEvent;
