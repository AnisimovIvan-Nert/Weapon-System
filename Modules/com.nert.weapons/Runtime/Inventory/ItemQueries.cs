using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

internal static class ItemQueries
{
    public static ItemKind KindOf(WorldContext world, SubjectId item)
    {
        if (world.Components<Magazine>().Has(item))
        {
            return ItemKind.Magazine;
        }

        return world.Components<Mod>().Has(item) ? ItemKind.Mod : ItemKind.None;
    }

    public static bool IsFree(WorldContext world, SubjectId item)
    {
        var kind = KindOf(world, item);
        if (kind == ItemKind.None || world.Components<StoredIn>().Has(item) || world.Components<AttachedTo>().Has(item))
        {
            return false;
        }

        var inserted = world.Components<InsertedMagazine>();
        for (var i = 0; i < inserted.Count; i++)
        {
            if (inserted.ValueAt(i).Magazine == item)
            {
                return false;
            }
        }

        return true;
    }

    public static int FindFreeSlot(WorldContext world, SubjectId inventory)
    {
        var inventories = world.Components<Inventory>();
        if (!inventories.Has(inventory))
        {
            return -1;
        }

        var capacity = inventories.Read(inventory).Capacity;
        for (var slot = 0; slot < capacity; slot++)
        {
            var occupant = FindInSlot(world, inventory, slot);
            if (occupant == default)
            {
                return slot;
            }
        }

        return -1;
    }

    public static SubjectId FindInSlot(WorldContext world, SubjectId inventory, int slot)
    {
        var stored = world.Components<StoredIn>();
        for (var i = 0; i < stored.Count; i++)
        {
            var place = stored.ValueAt(i);
            if (place.Inventory == inventory && place.Slot == slot)
            {
                return stored.SubjectAt(i);
            }
        }

        return default;
    }

    public static SubjectId FindAttached(WorldContext world, SubjectId weapon, ModSlot slot)
    {
        var attached = world.Components<AttachedTo>();
        for (var i = 0; i < attached.Count; i++)
        {
            var mount = attached.ValueAt(i);
            if (mount.Weapon == weapon && mount.Slot == slot)
            {
                return attached.SubjectAt(i);
            }
        }

        return default;
    }

    public static bool TryFindReplacement(WorldContext world, SubjectId weapon, out SubjectId magazine)
    {
        magazine = default;
        var sources = world.Components<AmmoSource>();
        if (!sources.Has(weapon))
        {
            return false;
        }

        var inventory = sources.Read(weapon).Inventory;
        var stored = world.Components<StoredIn>();
        var magazines = world.Components<Magazine>();
        var bestRounds = InsertedRounds(world, weapon);
        var bestSlot = int.MaxValue;

        for (var i = 0; i < stored.Count; i++)
        {
            var place = stored.ValueAt(i);
            var candidate = stored.SubjectAt(i);
            if (place.Inventory != inventory || !magazines.Has(candidate))
            {
                continue;
            }

            var rounds = magazines.Read(candidate).Rounds;
            var better = rounds > bestRounds || (rounds == bestRounds && magazine != default && place.Slot < bestSlot);
            if (!better)
            {
                continue;
            }

            magazine = candidate;
            bestRounds = rounds;
            bestSlot = place.Slot;
        }

        return magazine != default;
    }

    private static int InsertedRounds(WorldContext world, SubjectId weapon)
    {
        var inserted = world.Components<InsertedMagazine>();
        if (!inserted.Has(weapon))
        {
            return 0;
        }

        var magazine = inserted.Read(weapon).Magazine;
        return world.Components<Magazine>().Read(magazine).Rounds;
    }
}
