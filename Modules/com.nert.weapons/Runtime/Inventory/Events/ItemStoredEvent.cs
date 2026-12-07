using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ItemStoredEvent(SubjectId Target, SubjectId Item, int Slot, ItemKind Kind) : ISubjectEvent;
