namespace Nert.Foundation;

public readonly record struct SubjectCreatedEvent(SubjectId Target) : ISubjectEvent;
