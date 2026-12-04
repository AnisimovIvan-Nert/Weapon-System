using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct RoundsChangedEvent(SubjectId Target, int Rounds) : ISubjectEvent;
