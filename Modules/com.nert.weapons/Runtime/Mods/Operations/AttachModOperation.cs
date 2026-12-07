using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct AttachModOperation(SubjectId weapon, SubjectId mod) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;
    public SubjectId Mod => mod;

    public Verdict Validate(WorldContext world)
    {
        var mods = world.Components<Mod>();
        var sources = world.Components<AmmoSource>();
        if (!world.Components<Firearm>().Has(weapon) || !sources.Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.NotFirearm);
        }

        var stored = world.Components<StoredIn>();
        var available = mods.Has(mod) && (stored.Has(mod) || ItemQueries.IsFree(world, mod));
        if (!available)
        {
            return Refusals.Reject(weapon, WeaponRefusal.ItemUnavailable);
        }

        var slot = mods.Read(mod).Slot;
        var occupant = ItemQueries.FindAttached(world, weapon, slot);
        if (occupant == default)
        {
            return Verdict.Accept;
        }

        var inventory = sources.Read(weapon).Inventory;
        var freedSlot = stored.Has(mod) && stored.Read(mod).Inventory == inventory;
        var hasRoom = freedSlot || ItemQueries.FindFreeSlot(world, inventory) >= 0;
        return Refusals.Require(hasRoom, weapon, WeaponRefusal.InventoryFull);
    }

    public bool Execute(WorldContext world)
    {
        var state = world.Components<Mod>().Read(mod);
        if (world.Components<StoredIn>().Has(mod))
        {
            var take = new TakeItemOperation(mod);
            var taken = world.Execute(ref take);
            if (!taken.IsAccepted)
            {
                return false;
            }
        }

        var occupant = ItemQueries.FindAttached(world, weapon, state.Slot);
        if (occupant != default)
        {
            var detach = new DetachModOperation(weapon, state.Slot);
            var detached = world.Execute(ref detach);
            if (!detached.IsAccepted)
            {
                return false;
            }
        }

        var mount = new AttachedTo(weapon, state.Slot);
        world.Components<AttachedTo>().Add(mod, in mount);
        var attached = world.Components<AttachedMods>();
        var mods = attached.Read(weapon).With(state.Slot, mod);
        attached.Write(weapon) = mods;
        world.Events.Enqueue(new ModAttachedEvent(weapon, mod, state.Slot, state.Content));
        WeaponStatsRules.Update(world, weapon);
        return true;
    }
}
