using Nert.Simulation;

namespace Nert.Weapons;

public sealed class ReloadLock<TOperation> : IRule<TOperation>
    where TOperation : struct, IOperation, IWeaponAction
{
    public Verdict Check(WorldContext world, in TOperation operation)
    {
        var weapon = operation.Weapon;
        var reloading = world.Components<Reloading>().Has(weapon);
        return Refusals.Require(!reloading, weapon, WeaponRefusal.Reloading);
    }
}
