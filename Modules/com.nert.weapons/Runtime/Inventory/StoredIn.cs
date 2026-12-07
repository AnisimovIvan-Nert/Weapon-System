using Nert.Events;

namespace Nert.Weapons;

public readonly record struct StoredIn(SubjectId Inventory, int Slot);
