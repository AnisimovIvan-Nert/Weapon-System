using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ReloadFinishedEvent(SubjectId Target) : ISubjectEvent;
