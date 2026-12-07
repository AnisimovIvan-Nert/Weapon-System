namespace Nert.Weapons;

public readonly record struct Inventory(int Capacity)
{
    public const int MaxCapacity = 64;
}
