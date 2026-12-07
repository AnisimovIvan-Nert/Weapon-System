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
        var attached = world.Components<AttachedTo>();
        for (var i = attached.Count - 1; i >= 0; i--)
        {
            if (attached.ValueAt(i).Weapon == weapon) attached.Remove(attached.SubjectAt(i));
        }

        world.Subjects.Destroy(weapon);
        return true;
    }
}
