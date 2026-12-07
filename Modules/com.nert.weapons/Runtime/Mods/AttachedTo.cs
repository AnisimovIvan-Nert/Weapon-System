using Nert.Events;

namespace Nert.Weapons;

public readonly record struct AttachedTo(SubjectId Weapon, ModSlot Slot);
