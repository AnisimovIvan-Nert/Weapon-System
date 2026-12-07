using Nert.Events;

namespace Nert.Weapons;

public readonly record struct MagazineEjectedEvent(SubjectId Target, SubjectId Magazine, int Rounds) : ISubjectEvent;
