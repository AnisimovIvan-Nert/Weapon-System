namespace Nert.Foundation;

public readonly record struct SubjectDestroyedEvent(SubjectId Target) : ISubjectEvent;
