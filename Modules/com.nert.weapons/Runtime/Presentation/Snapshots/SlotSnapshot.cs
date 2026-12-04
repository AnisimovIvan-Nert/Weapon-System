namespace Nert.Weapons;

public readonly record struct SlotSnapshot(ItemKind Kind, AmmoSnapshot Ammo, ModSnapshot Mod);
