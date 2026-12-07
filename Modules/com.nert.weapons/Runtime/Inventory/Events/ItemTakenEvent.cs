using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ItemTakenEvent(SubjectId Target, SubjectId Item, int Slot) : ISubjectEvent;
