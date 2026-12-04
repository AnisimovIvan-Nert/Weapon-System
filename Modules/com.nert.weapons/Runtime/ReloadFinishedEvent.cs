using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ReloadFinishedEvent(SubjectId Target) : ISubjectEvent;
