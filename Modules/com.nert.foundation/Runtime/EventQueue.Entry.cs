namespace Nert.Foundation;

public sealed partial class EventQueue
{
    private readonly struct Entry(IEventBuffer buffer, int index, Revision revision)
    {
        public IEventBuffer Buffer { get; } = buffer;
        public int Index { get; } = index;
        public Revision Revision { get; } = revision;
    }
}