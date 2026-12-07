using System;

namespace Nert.Foundation;

public sealed partial class EventQueue
{
    private const int InitialCapacity = 16;

    private IEventBuffer[] _buffers = new IEventBuffer[InitialCapacity];
    private Entry[] _entries = new Entry[InitialCapacity];
    private int _entryCount;
    private int _committedCount;
    private bool _dispatching;

    public Revision Revision { get; private set; }
    public int CommittedCount => _committedCount;
    public int StagedCount => _entryCount - _committedCount;

    public void Enqueue<TEvent>(in TEvent @event)
        where TEvent : struct, ISubjectEvent
    {
        EnsureNotDispatching();

        var buffer = GetBuffer<TEvent>();
        var index = buffer.Add(in @event);

        if (_entryCount == _entries.Length)
        {
            Array.Resize(ref _entries, _entries.Length * 2);
        }

        var revision = Revision.Next();
        _entries[_entryCount++] = new Entry(buffer, index, revision);
    }

    public Revision Commit()
    {
        EnsureNotDispatching();

        Revision = Revision.Next();
        _committedCount = _entryCount;
        return Revision;
    }

    public void Rollback()
    {
        EnsureNotDispatching();

        for (var i = _committedCount; i < _entryCount; i++)
        {
            _entries[i].Buffer.TruncateTo(_entries[i].Index);
        }

        Array.Clear(_entries, _committedCount, StagedCount);
        _entryCount = _committedCount;
    }

    public void Dispatch(IEventReceiver receiver)
    {
        EnsureNotDispatching();

        if (StagedCount > 0)
        {
            throw new InvalidOperationException("Cannot dispatch while events are staged");
        }

        _dispatching = true;
        try
        {
            for (var i = 0; i < _committedCount; i++)
            {
                ref readonly var entry = ref _entries[i];
                entry.Buffer.Dispatch(entry.Index, entry.Revision, receiver);
            }
        }
        finally
        {
            Clear();
            _dispatching = false;
        }
    }

    private EventBuffer<TEvent> GetBuffer<TEvent>()
        where TEvent : struct, ISubjectEvent
    {
        var id = TypeIndex<ISubjectEvent, TEvent>.Value;
        if (id >= _buffers.Length)
        {
            var capacity = Math.Max(id + 1, _buffers.Length * 2);
            Array.Resize(ref _buffers, capacity);
        }

        if (_buffers[id] is EventBuffer<TEvent> buffer) return buffer;

        buffer = new EventBuffer<TEvent>();
        _buffers[id] = buffer;

        return buffer;
    }

    private void Clear()
    {
        for (var i = 0; i < _entryCount; i++)
        {
            _entries[i].Buffer.TruncateTo(0);
        }

        Array.Clear(_entries, 0, _entryCount);
        _entryCount = 0;
        _committedCount = 0;
    }

    private void EnsureNotDispatching()
    {
        if (_dispatching)
        {
            throw new InvalidOperationException("Event queue is dispatching");
        }
    }
}
