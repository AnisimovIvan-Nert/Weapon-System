namespace Nert.Weapons;

public readonly record struct ModDefinition(ContentId Id, ModSlot Slot, int ReloadPercent, bool Suppressor);
