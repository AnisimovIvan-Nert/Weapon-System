using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct TakeItemOperation(SubjectId item) : IOperation
{
    public Verdict Validate(WorldContext world)
        => Refusals.Require(world.Components<StoredIn>().Has(item), item, WeaponRefusal.ItemUnavailable);

    public bool Execute(WorldContext world)
    {
        var stored = world.Components<StoredIn>();
        var place = stored.Read(item);
        stored.Remove(item);
        world.Events.Enqueue(new ItemTakenEvent(place.Inventory, item, place.Slot));
        return true;
    }
}
