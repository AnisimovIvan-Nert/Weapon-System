using Nert.Events;

namespace Nert.Weapons;

public readonly record struct MagazineInsertedEvent(SubjectId Target, SubjectId Magazine, int Rounds) : ISubjectEvent;
