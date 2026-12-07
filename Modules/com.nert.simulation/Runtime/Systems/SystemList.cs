using System.Collections.Generic;

namespace Nert.Simulation;

public sealed class SystemList
{
    private readonly List<ISystem> _systems = [];

    public void Add(ISystem system)
    {
        _systems.Add(system);
    }

    internal void Update(WorldContext world)
    {
        for (var i = 0; i < _systems.Count; i++)
        {
            _systems[i].Update(world);
        }
    }
}
