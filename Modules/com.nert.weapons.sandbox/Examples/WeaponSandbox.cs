using Nert.Foundation;
using Nert.Unity;
using Nert.Weapons.Authoring;
using UnityEngine;

namespace Nert.Weapons.Sandbox;

public sealed class WeaponSandbox : SimulationHost, ISandboxActions
{
    [SerializeField] private LoadoutAsset _loadout;

    private readonly InputSession _session = new();
    private WeaponCatalog _catalog;
    private LoadoutDefinition _definition;
    private SandboxInterface _interface;
    private SandboxWeapon _weapon;

    protected override void Awake()
    {
        base.Awake();
        _catalog = _loadout.CreateCatalog();
        _definition = _loadout.ToDefinition();
        _interface = new SandboxInterface(transform, this, _session);
        Build();
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        _interface.Refresh(World.Time.Tick);
    }

    protected override void OnBeforeStep()
    {
        _session.BeforeStep(World);
    }

    protected override void OnStepped()
    {
        _session.AfterStep(World);
    }

    private void OnDestroy()
    {
        _interface.Dispose();
    }

    void ISandboxActions.Fire()
    {
        if (_session.IsReplaying)
        {
            return;
        }

        _weapon.Fire();
    }

    void ISandboxActions.StartReload()
    {
        if (_session.IsReplaying)
        {
            return;
        }

        _weapon.StartReload();
    }

    void ISandboxActions.ToggleMod(SubjectId mod)
    {
        if (_session.IsReplaying)
        {
            return;
        }

        _weapon.ToggleMod(mod);
    }

    void ISandboxActions.Record()
    {
        Rebuild();
        _session.StartRecording(World);
        _interface.Refresh(World.Time.Tick);
    }

    void ISandboxActions.Stop()
    {
        _session.StopRecording(World);
        _interface.Refresh(World.Time.Tick);
    }

    void ISandboxActions.Replay()
    {
        Rebuild();
        _session.StartReplay(World);
        _interface.Refresh(World.Time.Tick);
    }

    private void Build()
    {
        _weapon = new SandboxWeapon(World, Models, _catalog, _definition);
        _interface.Build(Models, _weapon, _catalog, World.Time.TicksPerSecond);
    }

    private void Rebuild()
    {
        Restart();
        Build();
    }
}
