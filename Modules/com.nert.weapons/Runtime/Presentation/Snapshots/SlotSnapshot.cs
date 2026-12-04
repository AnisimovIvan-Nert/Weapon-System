namespace Nert.Weapons;

public readonly record struct SlotSnapshot(ItemKind Kind, MagazineSnapshot Magazine, ModSnapshot Mod);
