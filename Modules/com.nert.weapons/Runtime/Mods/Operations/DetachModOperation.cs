using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct DetachModOperation(SubjectId weapon, ModSlot slot) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;
    public ModSlot Slot => slot;

    public Verdict Validate(WorldContext world)
    {
        var sources = world.Components<AmmoSource>();
        if (!sources.Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.NotFirearm);
        }

        var mod = ItemQueries.FindAttached(world, weapon, slot);
        if (mod == default)
        {
            return Refusals.Reject(weapon, WeaponRefusal.SlotEmpty);
        }

        var inventory = sources.Read(weapon).Inventory;
        var hasRoom = ItemQueries.FindFreeSlot(world, inventory) >= 0;
        return Refusals.Require(hasRoom, weapon, WeaponRefusal.InventoryFull);
    }

    public bool Execute(WorldContext world)
    {
        var mod = ItemQueries.FindAttached(world, weapon, slot);
        var content = world.Components<Mod>().Read(mod).Content;
        var inventory = world.Components<AmmoSource>().Read(weapon).Inventory;
        var inventorySlot = ItemQueries.FindFreeSlot(world, inventory);

        world.Components<AttachedTo>().Remove(mod);
        var attached = world.Components<AttachedMods>();
        var mods = attached.Read(weapon).With(slot, default);
        attached.Write(weapon) = mods;
        world.Events.Enqueue(new ModDetachedEvent(weapon, mod, slot, content));
        WeaponStatsRules.Update(world, weapon);
        var store = new StoreItemOperation(inventory, mod, inventorySlot);
        var stored = world.Execute(ref store);
        return stored.IsAccepted;
    }
}
