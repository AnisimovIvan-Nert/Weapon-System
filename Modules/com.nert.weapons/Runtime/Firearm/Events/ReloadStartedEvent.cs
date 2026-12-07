using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ReloadStartedEvent(SubjectId Target, long FinishTick) : ISubjectEvent;
