using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct AttachedTo(SubjectId Weapon, ModSlot Slot);
