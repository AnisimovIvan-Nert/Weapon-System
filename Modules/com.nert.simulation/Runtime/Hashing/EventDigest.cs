using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class EventDigest : IEventReceiver
{
    public ulong Value { get; private set; } = StableHash.Seed;
    public int Count { get; private set; }

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        var hash = StableHash.Mix(Value, revision.Value);
        hash = StableHash.Mix(hash, StableTypeKey<TEvent>.Value);
        var eventHash = EqualityComparer<TEvent>.Default.GetHashCode(@event);
        Value = StableHash.Mix(hash, eventHash);
        Count++;
    }
}
