using Nert.Events;

namespace Nert.Weapons;

public readonly record struct RoundsChangedEvent(SubjectId Target, int Rounds) : ISubjectEvent;
