using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation.Tests;

internal readonly record struct ShotFiredEvent(SubjectId Target, int AmmoLeft) : ISubjectEvent;

internal readonly record struct ReloadStartedEvent(SubjectId Target) : ISubjectEvent;

internal readonly record struct ReloadFinishedEvent(SubjectId Target, int Rounds) : ISubjectEvent;

internal readonly record struct AmmoSnapshot(int Rounds, bool Reloading);

internal interface IAmmoAspect : IAspect
{
    AmmoSnapshot Ammo { get; }
}

internal interface IShotCounterAspect : IAspect
{
    int Shots { get; }
}

internal interface IPistolModel
    : IAmmoAspect
    , IShotCounterAspect;

internal sealed class PistolModel(SubjectId subject, AmmoSnapshot initial)
    : Model(subject)
    , IPistolModel
    , IEventHandler<ShotFiredEvent>
    , IEventHandler<ReloadStartedEvent>
    , IEventHandler<ReloadFinishedEvent>
{
    private AmmoSnapshot _ammo = initial;
    private int _shots;

    public AmmoSnapshot Ammo => _ammo;
    public int Shots => _shots;

    public void Handle(Revision revision, in ShotFiredEvent @event)
    {
        Set(ref _ammo, _ammo with { Rounds = @event.AmmoLeft });
        Set(ref _shots, _shots + 1);
    }

    public void Handle(Revision revision, in ReloadStartedEvent @event)
        => Set(ref _ammo, _ammo with { Reloading = true });

    public void Handle(Revision revision, in ReloadFinishedEvent @event)
        => Set(ref _ammo, new AmmoSnapshot(@event.Rounds, false));
}

internal sealed class FakeWeapons
{
    private readonly Dictionary<SubjectId, AmmoSnapshot> _ammo = new();

    public EventQueue Queue { get; } = new();

    public void Add(SubjectId pistol, int rounds) => _ammo[pistol] = new AmmoSnapshot(rounds, false);

    public AmmoSnapshot Read(SubjectId pistol) => _ammo[pistol];

    public void Fire(SubjectId pistol)
    {
        var rounds = _ammo[pistol].Rounds - 1;
        _ammo[pistol] = _ammo[pistol] with { Rounds = rounds };
        Queue.Enqueue(new ShotFiredEvent(pistol, rounds));
        Queue.Commit();
    }

    public void StartReload(SubjectId pistol)
    {
        _ammo[pistol] = _ammo[pistol] with { Reloading = true };
        Queue.Enqueue(new ReloadStartedEvent(pistol));
        Queue.Commit();
    }

    public void FinishReload(SubjectId pistol, int rounds)
    {
        _ammo[pistol] = new AmmoSnapshot(rounds, false);
        Queue.Enqueue(new ReloadFinishedEvent(pistol, rounds));
        Queue.Commit();
    }

    public ModelRegistry CreateRegistry()
    {
        var registry = new ModelRegistry(Queue);
        registry.Register(_ammo.ContainsKey, subject => new PistolModel(subject, Read(subject)));
        return registry;
    }
}
