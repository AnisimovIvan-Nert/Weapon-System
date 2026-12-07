using System.Collections.Generic;
using Nert.Events;

namespace Nert.Simulation.Tests;

internal sealed class EventLog : IEventReceiver
{
    public List<string> Entries { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        switch (@event)
        {
            case SubjectCreatedEvent created:
                Entries.Add($"created {created.Target}");
                break;
            case SubjectDestroyedEvent destroyed:
                Entries.Add($"destroyed {destroyed.Target}");
                break;
            case HealthChangedEvent changed:
                Entries.Add($"health {changed.Target.Index} {changed.Value} @{revision.Value}");
                break;
        }
    }
}
