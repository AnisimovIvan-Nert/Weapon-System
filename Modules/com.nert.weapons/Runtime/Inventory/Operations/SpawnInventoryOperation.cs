using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public struct SpawnInventoryOperation(int capacity) : IOperation
{
    public SubjectId Inventory { get; private set; }

    public Verdict Validate(World world) => Refusals.Require(capacity > 0, default, WeaponRefusal.InvalidArgument);

    public bool Execute(World world)
    {
        Inventory = world.Create();
        var inventory = new Inventory(capacity);
        world.Components<Inventory>().Add(Inventory, in inventory);
        return true;
    }
}
