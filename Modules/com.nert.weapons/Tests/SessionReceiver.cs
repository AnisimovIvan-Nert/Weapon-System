using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons.Tests;

internal sealed class SessionReceiver : IEventReceiver
{
    private readonly EventDigest _digest = new();

    public ulong Digest => _digest.Value;
    public int Shots { get; private set; }
    public int Reloads { get; private set; }
    public int Swaps { get; private set; }
    public int Refusals { get; private set; }

    public void Receive<TEvent>(Revision revision, in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        _digest.Receive(revision, in @event);
        switch (@event)
        {
            case ShotFiredEvent:
                Shots++;
                break;
            case ReloadFinishedEvent:
                Reloads++;
                break;
            case ModAttachedEvent:
                Swaps++;
                break;
            case OperationRejectedEvent:
                Refusals++;
                break;
        }
    }
}
