using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly struct DespawnFirearmOperation(SubjectId weapon) : IOperation, IWeaponAction
{
    public SubjectId Weapon => weapon;

    public Verdict Validate(WorldContext world)
        => Refusals.Require(world.Components<Firearm>().Has(weapon), weapon, WeaponRefusal.NotFirearm);

    public bool Execute(WorldContext world)
    {
        var mods = world.Components<AttachedMods>().Read(weapon);
        var attached = world.Components<AttachedTo>();
        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var mod = mods[(ModSlot)slot];
            if (mod != default) attached.Remove(mod);
        }

        var inserted = world.Components<InsertedMagazine>();
        if (inserted.Has(weapon))
        {
            var magazine = inserted.Read(weapon).Magazine;
            world.Components<InsertedIn>().Remove(magazine);
        }

        world.Subjects.Destroy(weapon);
        return true;
    }
}
