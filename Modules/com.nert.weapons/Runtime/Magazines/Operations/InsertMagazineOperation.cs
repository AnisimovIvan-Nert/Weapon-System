using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct InsertMagazineOperation(SubjectId weapon, SubjectId magazine) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(WorldContext world)
    {
        if (!world.Components<Firearm>().Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.NotFirearm);
        }

        if (world.Components<InsertedMagazine>().Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.SlotOccupied);
        }

        var available = world.Components<Magazine>().Has(magazine) && ItemQueries.IsFree(world, magazine);
        return Refusals.Require(available, weapon, WeaponRefusal.ItemUnavailable);
    }

    public bool Execute(WorldContext world)
    {
        var inserted = new InsertedMagazine(magazine);
        world.Components<InsertedMagazine>().Add(weapon, in inserted);
        var link = new InsertedIn(weapon);
        world.Components<InsertedIn>().Add(magazine, in link);
        var rounds = world.Components<Magazine>().Read(magazine).Rounds;
        world.Events.Enqueue(new MagazineInsertedEvent(weapon, magazine, rounds));
        return true;
    }
}
