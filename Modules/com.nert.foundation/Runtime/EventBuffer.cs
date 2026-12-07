using System;

namespace Nert.Foundation;

internal interface IEventBuffer
{
    void Dispatch(int index, Revision revision, IEventReceiver receiver);
    void TruncateTo(int count);
}

internal sealed class EventBuffer<TEvent> : IEventBuffer
    where TEvent : struct, ISubjectEvent
{
    private const int InitialCapacity = 4;

    private TEvent[] _items = new TEvent[InitialCapacity];
    private int _count;

    public int Add(in TEvent item)
    {
        if (_count == _items.Length)
        {
            Array.Resize(ref _items, _items.Length * 2);
        }

        _items[_count] = item;
        return _count++;
    }

    public void Dispatch(int index, Revision revision, IEventReceiver receiver)
        => receiver.Receive(revision, in _items[index]);

    public void TruncateTo(int count)
    {
        if (count >= _count)
        {
            return;
        }

        Array.Clear(_items, count, _count - count);
        _count = count;
    }
}
