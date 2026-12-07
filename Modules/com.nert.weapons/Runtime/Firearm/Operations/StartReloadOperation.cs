using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct StartReloadOperation(SubjectId weapon) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(WorldContext world)
    {
        if (!world.Components<Firearm>().Has(weapon))
        {
            return Refusals.Reject(weapon, WeaponRefusal.NotFirearm);
        }

        var found = ItemQueries.TryFindReplacement(world, weapon, out _);
        return Refusals.Require(found, weapon, WeaponRefusal.NoFullerMagazine);
    }

    public bool Execute(WorldContext world)
    {
        var stats = world.Components<WeaponStats>().Read(weapon);
        var reloading = new Reloading(world.Time.Tick + stats.ReloadTicks);
        world.Components<Reloading>().Add(weapon, in reloading);
        world.Events.Enqueue(new ReloadStartedEvent(weapon, reloading.FinishTick));
        return true;
    }
}
