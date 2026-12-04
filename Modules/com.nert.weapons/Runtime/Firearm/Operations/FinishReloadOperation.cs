using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct FinishReloadOperation(SubjectId weapon) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(World world)
        => Refusals.Require(world.Components<Reloading>().Has(weapon), weapon, WeaponRefusal.NotReloading);

    public bool Execute(World world)
    {
        world.Components<Reloading>().Remove(weapon);
        if (ItemQueries.TryFindReplacement(world, weapon, out var magazine) && !Swap(world, magazine))
        {
            return false;
        }

        world.Events.Enqueue(new ReloadFinishedEvent(weapon));
        return true;
    }

    private bool Swap(World world, SubjectId magazine)
    {
        var take = new TakeItemOperation(magazine);
        var taken = world.Execute(ref take);
        if (!taken.Accepted)
        {
            return false;
        }

        if (world.Components<InsertedMagazine>().Has(weapon))
        {
            var eject = new EjectMagazineOperation(weapon);
            var ejected = world.Execute(ref eject);
            if (!ejected.Accepted)
            {
                return false;
            }
        }

        var insert = new InsertMagazineOperation(weapon, magazine);
        var inserted = world.Execute(ref insert);
        return inserted.Accepted;
    }
}
