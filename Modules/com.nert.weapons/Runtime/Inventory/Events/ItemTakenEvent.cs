using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ItemTakenEvent(SubjectId Target, SubjectId Item, int Slot) : ISubjectEvent;
