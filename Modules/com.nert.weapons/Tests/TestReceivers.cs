using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Weapons.Tests;

internal sealed class NullReceiver : IEventReceiver
{
    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
    }
}

internal sealed class CountingReceiver<TCounted> : IEventReceiver
    where TCounted : struct, ISubjectEvent
{
    public int Count { get; private set; }

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        if (@event is TCounted) Count++;
    }
}

internal sealed class RefusalReceiver : IEventReceiver
{
    public List<(SubjectId, WeaponRefusal)> Refusals { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        if (@event is not Simulation.OperationRejectedEvent rejected)
        {
            return;
        }

        var reason = Weapons.Refusals.ReasonOf(rejected.Reason);
        Refusals.Add((rejected.Target, reason));
    }
}

internal sealed class WeaponEventLog : IEventReceiver
{
    public List<string> Entries { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        switch (@event)
        {
            case ShotFiredEvent shot:
                Entries.Add($"@{revision.Value} shot {shot.RoundsLeft}{(shot.Suppressed ? " quiet" : string.Empty)}");
                break;
            case DryFiredEvent:
                Entries.Add($"@{revision.Value} click");
                break;
            case ReloadStartedEvent:
                Entries.Add($"@{revision.Value} reload started");
                break;
            case ItemTakenEvent taken:
                Entries.Add($"@{revision.Value} taken from {taken.Slot}");
                break;
            case MagazineEjectedEvent ejected:
                Entries.Add($"@{revision.Value} ejected {ejected.Rounds}");
                break;
            case ItemStoredEvent stored:
                Entries.Add($"@{revision.Value} stored in {stored.Slot}");
                break;
            case MagazineInsertedEvent inserted:
                Entries.Add($"@{revision.Value} inserted {inserted.Rounds}");
                break;
            case ModAttachedEvent attached:
                Entries.Add($"@{revision.Value} attached {TestContent.Catalog.NameOf(attached.Content)}");
                break;
            case ModDetachedEvent detached:
                Entries.Add($"@{revision.Value} detached {TestContent.Catalog.NameOf(detached.Content)}");
                break;
            case StatsChangedEvent stats:
                Entries.Add($"@{revision.Value} stats {stats.ReloadTicks}{(stats.Suppressed ? " quiet" : string.Empty)}");
                break;
            case ReloadFinishedEvent:
                Entries.Add($"@{revision.Value} reload finished");
                break;
        }
    }
}
