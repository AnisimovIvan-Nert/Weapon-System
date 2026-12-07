using System;
using Nert.Foundation;

namespace Nert.Simulation;

internal sealed partial class OperationQueue
{
    private const int InitialCapacity = 16;

    private IOperationBuffer[] _buffers = new IOperationBuffer[InitialCapacity];
    private Entry[] _entries = new Entry[InitialCapacity];
    private int _count;

    public void Add<TOperation>(in TOperation operation)
        where TOperation : struct, IOperation
    {
        var buffer = GetBuffer<TOperation>();
        var index = buffer.Add(in operation);

        if (_count == _entries.Length)
        {
            Array.Resize(ref _entries, _entries.Length * 2);
        }

        _entries[_count++] = new Entry(buffer, index);
    }

    public void Run(World world)
    {
        try
        {
            for (var i = 0; i < _count; i++)
            {
                var entry = _entries[i];
                entry.Buffer.Execute(entry.Index, world);
            }
        }
        finally
        {
            Clear();
        }
    }

    private OperationBuffer<TOperation> GetBuffer<TOperation>()
        where TOperation : struct, IOperation
    {
        var id = TypeIndex<IOperation, TOperation>.Value;
        if (id >= _buffers.Length)
        {
            var capacity = Math.Max(id + 1, _buffers.Length * 2);
            Array.Resize(ref _buffers, capacity);
        }

        if (_buffers[id] is OperationBuffer<TOperation> buffer) return buffer;

        buffer = new OperationBuffer<TOperation>();
        _buffers[id] = buffer;
        return buffer;
    }

    private void Clear()
    {
        for (var i = 0; i < _count; i++)
        {
            _entries[i].Buffer.Clear();
        }

        Array.Clear(_entries, 0, _count);
        _count = 0;
    }
}
