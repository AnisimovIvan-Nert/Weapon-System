using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public sealed class WeaponCommands(World world)
{
    public void Fire(SubjectId weapon)
    {
        world.Schedule(new FireOperation(weapon));
    }

    public void StartReload(SubjectId weapon)
    {
        world.Schedule(new StartReloadOperation(weapon));
    }

    public void Attach(SubjectId weapon, SubjectId mod)
    {
        world.Schedule(new AttachModOperation(weapon, mod));
    }

    public void Detach(SubjectId weapon, ModSlot slot)
    {
        world.Schedule(new DetachModOperation(weapon, slot));
    }

    public void Despawn(SubjectId weapon)
    {
        world.Schedule(new DespawnFirearmOperation(weapon));
    }
}
