namespace Nert.Weapons;

public readonly record struct InventorySnapshot(int Capacity, int Stored, int Rounds, int Changes);
