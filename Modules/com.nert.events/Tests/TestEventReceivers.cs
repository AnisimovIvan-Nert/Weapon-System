using System.Collections.Generic;

namespace Nert.Events.Tests;

internal sealed class EventLog : IEventReceiver
{
    public List<string> Entries { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        var description = @event switch
        {
            ShotFiredEvent shot => $"shot {shot.Target.Index}:{shot.AmmoLeft}",
            AmmoChangedEvent ammo => $"ammo {ammo.Target.Index}:{ammo.Count}",
            SubjectDestroyedEvent destroyed => $"destroyed {destroyed.Target.Index}",
            _ => $"unknown {@event.Target.Index}"
        };
        Entries.Add($"r{revision.Value} {description}");
    }
}

internal sealed class EventCounter : IEventReceiver
{
    public int Count { get; private set; }

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        Count++;
    }
}

internal sealed class ReenteringEventReceiver(EventQueue queue) : IEventReceiver
{
    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        queue.Enqueue(new ShotFiredEvent(@event.Target, 0));
    }
}
