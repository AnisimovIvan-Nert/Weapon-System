namespace Nert.Presentation;

internal sealed partial class EventJournal
{
    private readonly struct Entry(EventChannel channel, int index)
    {
        public EventChannel Channel { get; } = channel;
        public int Index { get; } = index;
    }
}
