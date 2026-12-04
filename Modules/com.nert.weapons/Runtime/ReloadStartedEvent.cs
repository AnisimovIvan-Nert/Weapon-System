using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ReloadStartedEvent(SubjectId Target, long FinishTick) : ISubjectEvent;
