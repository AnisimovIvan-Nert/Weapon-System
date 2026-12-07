using Nert.Foundation;

namespace Nert.Simulation.Tests;

internal sealed class CountingReceiver : IEventReceiver
{
    public int Count { get; private set; }

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        Count++;
    }
}
