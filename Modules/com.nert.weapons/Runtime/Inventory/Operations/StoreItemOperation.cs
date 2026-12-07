using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct StoreItemOperation(SubjectId inventory, SubjectId item, int slot) : IOperation
{
    public Verdict Validate(WorldContext world)
    {
        var inventories = world.Components<Inventory>();
        if (!inventories.Has(inventory))
        {
            return Refusals.Reject(inventory, WeaponRefusal.InvalidArgument);
        }

        if (slot < 0 || slot >= inventories.Read(inventory).Capacity)
        {
            return Refusals.Reject(inventory, WeaponRefusal.InventoryFull);
        }

        var occupant = ItemQueries.FindInSlot(world, inventory, slot);
        if (occupant != default)
        {
            return Refusals.Reject(inventory, WeaponRefusal.SlotOccupied);
        }

        return Refusals.Require(ItemQueries.IsFree(world, item), inventory, WeaponRefusal.ItemUnavailable);
    }

    public bool Execute(WorldContext world)
    {
        var place = new StoredIn(inventory, slot);
        world.Components<StoredIn>().Add(item, in place);
        var kind = ItemQueries.KindOf(world, item);
        world.Events.Enqueue(new ItemStoredEvent(inventory, item, slot, kind));
        return true;
    }
}
