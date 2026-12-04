using System;

namespace Nert.Presentation;

internal sealed partial class EventJournal
{
    private const int InitialCapacity = 16;

    private Entry[] _entries = new Entry[InitialCapacity];
    private int _count;

    public void Add(EventChannel channel, int index)
    {
        if (_count == _entries.Length)
        {
            Array.Resize(ref _entries, _entries.Length * 2);
        }

        _entries[_count++] = new Entry(channel, index);
    }

    public void Deliver()
    {
        for (var i = 0; i < _count; i++)
        {
            _entries[i].Channel.Deliver(_entries[i].Index);
        }
    }

    public void Clear()
    {
        for (var i = 0; i < _count; i++)
        {
            _entries[i].Channel.Clear();
        }

        Array.Clear(_entries, 0, _count);
        _count = 0;
    }
}
