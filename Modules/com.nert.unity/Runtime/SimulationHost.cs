using Nert.Foundation;
using Nert.Presentation;
using Nert.Simulation;
using UnityEngine;

namespace Nert.Unity;

public abstract class SimulationHost : MonoBehaviour
{
    private const int MaxStepsPerFrame = 8;

    [SerializeField] private int _ticksPerSecond = 60;

    private double _accumulator;

    public EventQueue Events { get; private set; }
    public World World { get; private set; }
    public ModelRegistry Models { get; private set; }

    protected virtual void Awake()
    {
        CreateSimulation();
    }

    protected virtual void Update()
    {
        _accumulator += Time.deltaTime;
        var step = 1.0 / World.Time.TicksPerSecond;
        var steps = 0;
        while (_accumulator >= step && steps < MaxStepsPerFrame)
        {
            OnBeforeStep();
            World.Step();
            OnStepped();
            _accumulator -= step;
            steps++;
        }

        if (steps == MaxStepsPerFrame) _accumulator = 0;
    }

    protected virtual void LateUpdate()
    {
        Models.Update();
    }

    protected void Restart()
    {
        _accumulator = 0;
        CreateSimulation();
    }

    protected virtual void OnBeforeStep()
    {
    }

    protected virtual void OnStepped()
    {
    }

    private void CreateSimulation()
    {
        Events = new EventQueue();
        World = new World(Events, _ticksPerSecond);
        Models = new ModelRegistry(Events);
    }
}
