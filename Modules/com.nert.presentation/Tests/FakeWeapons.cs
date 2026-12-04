using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation.Tests;

internal readonly record struct ShotFiredEvent(SubjectId Target, int AmmoLeft) : ISubjectEvent;

internal readonly record struct ReloadStartedEvent(SubjectId Target) : ISubjectEvent;

internal readonly record struct ReloadFinishedEvent(SubjectId Target, int Rounds) : ISubjectEvent;

internal readonly record struct AmmoSnapshot(int Rounds, bool Reloading);

internal sealed class AmmoAspect(SubjectId subject, AmmoSnapshot initial)
    : Model<AmmoSnapshot>(subject, initial)
    , IEventHandler<ShotFiredEvent>
    , IEventHandler<ReloadStartedEvent>
    , IEventHandler<ReloadFinishedEvent>
{
    public void Handle(Revision revision, in ShotFiredEvent @event)
        => Current = Current with { Rounds = @event.AmmoLeft };

    public void Handle(Revision revision, in ReloadStartedEvent @event)
        => Current = Current with { Reloading = true };

    public void Handle(Revision revision, in ReloadFinishedEvent @event)
        => Current = new AmmoSnapshot(@event.Rounds, false);
}

internal sealed class ShotCounterAspect(SubjectId subject) : Model<int>(subject, 0), IEventHandler<ShotFiredEvent>
{
    public void Handle(Revision revision, in ShotFiredEvent @event) => Current++;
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
        registry.Register(subject => new AmmoAspect(subject, Read(subject)));
        registry.Register(subject => new ShotCounterAspect(subject));
        return registry;
    }
}
