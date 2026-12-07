using Nert.Simulation;

namespace Nert.Weapons;

public static class WeaponRules
{
    public static void Register(World world)
    {
        world.Rules.Add(new ReloadLock<FireOperation>());
        world.Rules.Add(new ReloadLock<StartReloadOperation>());
        world.Rules.Add(new ReloadLock<AttachModOperation>());
        world.Rules.Add(new ReloadLock<DetachModOperation>());
    }
}
