using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public struct SpawnFirearmOperation(int reloadTicks, SubjectId inventory) : IOperation
{
    public SubjectId Weapon { get; private set; }

    public Verdict Validate(WorldContext world)
        => Refusals.Require(reloadTicks >= 0 && world.Components<Inventory>().Has(inventory), default, WeaponRefusal.InvalidArgument);

    public bool Execute(WorldContext world)
    {
        Weapon = world.Subjects.Create();
        var firearm = new Firearm(reloadTicks);
        world.Components<Firearm>().Add(Weapon, in firearm);
        var source = new AmmoSource(inventory);
        world.Components<AmmoSource>().Add(Weapon, in source);
        var mods = new AttachedMods();
        world.Components<AttachedMods>().Add(Weapon, in mods);
        WeaponStatsRules.Update(world, Weapon);
        return true;
    }
}
