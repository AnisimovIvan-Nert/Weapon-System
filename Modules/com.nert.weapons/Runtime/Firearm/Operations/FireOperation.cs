using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct FireOperation(SubjectId weapon) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(WorldContext world)
        => Refusals.Require(world.Components<Firearm>().Has(weapon), weapon, WeaponRefusal.NotFirearm);

    public bool Execute(WorldContext world)
    {
        var inserted = world.Components<InsertedMagazine>();
        var magazines = world.Components<Magazine>();
        var magazine = inserted.Has(weapon) ? inserted.Read(weapon).Magazine : default;
        if (magazine == default || magazines.Read(magazine).Rounds == 0)
        {
            world.Events.Enqueue(new DryFiredEvent(weapon));
            return true;
        }

        var suppressed = world.Components<WeaponStats>().Read(weapon).Suppressed;
        ref var state = ref magazines.Write(magazine);
        state.Rounds--;
        world.Events.Enqueue(new RoundsChangedEvent(magazine, state.Rounds));
        world.Events.Enqueue(new ShotFiredEvent(weapon, state.Rounds, suppressed));
        return true;
    }
}
