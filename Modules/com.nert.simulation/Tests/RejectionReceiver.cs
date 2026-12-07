using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation.Tests;

internal sealed class RejectionReceiver : IEventReceiver
{
    public List<OperationRejectedEvent> Rejections { get; } = [];

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        if (@event is OperationRejectedEvent rejected) Rejections.Add(rejected);
    }
}
