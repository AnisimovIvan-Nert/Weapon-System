using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public struct SpawnModOperation(ModDefinition definition) : IOperation
{
    public SubjectId Mod { get; private set; }

    public Verdict Validate(WorldContext world)
    {
        var valid = definition.Id != default && definition.Slot is >= ModSlot.Muzzle and <= ModSlot.Magwell && definition.ReloadPercent >= 0;
        return Refusals.Require(valid, default, WeaponRefusal.InvalidArgument);
    }

    public bool Execute(WorldContext world)
    {
        Mod = world.Subjects.Create();
        var mod = new Mod(definition.Id, definition.Slot);
        world.Components<Mod>().Add(Mod, in mod);

        if (definition.ReloadPercent != 0)
        {
            var speed = new ReloadSpeed(definition.ReloadPercent);
            world.Components<ReloadSpeed>().Add(Mod, in speed);
        }

        if (definition.Suppressor)
        {
            var suppressor = new Suppressor();
            world.Components<Suppressor>().Add(Mod, in suppressor);
        }

        return true;
    }
}
