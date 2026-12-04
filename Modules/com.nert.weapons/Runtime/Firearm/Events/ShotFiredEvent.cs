using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ShotFiredEvent(SubjectId Target, int RoundsLeft, bool Suppressed) : ISubjectEvent;
