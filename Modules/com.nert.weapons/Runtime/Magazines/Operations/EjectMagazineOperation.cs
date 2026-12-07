using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct EjectMagazineOperation(SubjectId weapon) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(WorldContext world)
    {
        var sources = world.Components<AmmoSource>();
        if (!sources.Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.NotFirearm);
        }

        if (!world.Components<InsertedMagazine>().Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.SlotEmpty);
        }

        var inventory = sources.Read(weapon).Inventory;
        var hasRoom = ItemQueries.FindFreeSlot(world, inventory) >= 0;
        return Refusals.Require(hasRoom, weapon, WeaponRefusal.InventoryFull);
    }

    public bool Execute(WorldContext world)
    {
        var inserted = world.Components<InsertedMagazine>();
        var magazine = inserted.Read(weapon).Magazine;
        var inventory = world.Components<AmmoSource>().Read(weapon).Inventory;
        var slot = ItemQueries.FindFreeSlot(world, inventory);
        var rounds = world.Components<Magazine>().Read(magazine).Rounds;

        inserted.Remove(weapon);
        world.Components<InsertedIn>().Remove(magazine);
        world.Events.Enqueue(new MagazineEjectedEvent(weapon, magazine, rounds));
        var store = new StoreItemOperation(inventory, magazine, slot);
        var stored = world.Execute(ref store);
        return stored.IsAccepted;
    }
}
