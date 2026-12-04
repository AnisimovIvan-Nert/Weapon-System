using Nert.Simulation;

namespace Nert.Weapons;

public sealed class ReloadSystem : ISystem
{
    public void Update(World world)
    {
        var reloading = world.Components<Reloading>();
        for (var i = reloading.Count - 1; i >= 0; i--)
        {
            if (reloading.ValueAt(i).FinishTick > world.Tick)
            {
                continue;
            }

            var weapon = reloading.SubjectAt(i);
            var finish = new FinishReloadOperation(weapon);
            world.Execute(ref finish);
        }
    }
}
