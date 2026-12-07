using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public struct SpawnInventoryOperation(int capacity) : IOperation
{
    public SubjectId Inventory { get; private set; }

    public Verdict Validate(WorldContext world)
        => Refusals.Require(capacity > 0 && capacity <= Weapons.Inventory.MaxCapacity, default, WeaponRefusal.InvalidArgument);

    public bool Execute(WorldContext world)
    {
        Inventory = world.Subjects.Create();
        var inventory = new Inventory(capacity);
        world.Components<Inventory>().Add(Inventory, in inventory);
        return true;
    }
}
