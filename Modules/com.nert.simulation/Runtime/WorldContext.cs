using Nert.Foundation;

namespace Nert.Simulation;

public sealed class WorldContext
{
    private readonly World _world;

    internal WorldContext(World world)
    {
        _world = world;
    }

    public EventQueue Events => _world.Events;
    public WorldClock Time => _world.Time;
    public Subjects Subjects => _world.Subjects;

    public ComponentStore<TComponent> Components<TComponent>()
        where TComponent : struct
        => _world.Components<TComponent>();

    public Verdict Execute<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
        => _world.Execute(ref operation);

    public void Schedule<TOperation>(in TOperation operation)
        where TOperation : struct, IOperation
        => _world.Schedule(in operation);
}
