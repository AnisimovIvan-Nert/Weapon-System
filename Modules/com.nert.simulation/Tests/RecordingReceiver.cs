using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation.Tests;

internal sealed class RecordingReceiver : IEventReceiver
{
    public List<string> Log { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        switch (@event)
        {
            case SubjectCreatedEvent created:
                Log.Add($"created {created.Target}");
                break;
            case SubjectDestroyedEvent destroyed:
                Log.Add($"destroyed {destroyed.Target}");
                break;
            case HealthChangedEvent changed:
                Log.Add($"health {changed.Target.Index} {changed.Value} @{revision.Value}");
                break;
        }
    }
}
