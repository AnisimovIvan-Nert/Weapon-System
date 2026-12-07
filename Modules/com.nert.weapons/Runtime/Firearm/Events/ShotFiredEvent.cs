using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ShotFiredEvent(SubjectId Target, int RoundsLeft, bool Suppressed) : ISubjectEvent;
