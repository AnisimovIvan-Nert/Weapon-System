using Nert.Simulation;

namespace Nert.Weapons;

public static class WeaponRules
{
    public static void Register(World world)
    {
        world.AddRule(new ReloadLock<FireOperation>());
        world.AddRule(new ReloadLock<StartReloadOperation>());
        world.AddRule(new ReloadLock<AttachModOperation>());
        world.AddRule(new ReloadLock<DetachModOperation>());
    }
}
