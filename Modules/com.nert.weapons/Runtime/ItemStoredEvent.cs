using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ItemStoredEvent(SubjectId Target, SubjectId Item, int Slot, ItemKind Kind) : ISubjectEvent;
