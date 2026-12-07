using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class InputCodecs
{
    private readonly Dictionary<int, CodecEntry> _byId = new();
    private CodecEntry[] _byType = new CodecEntry[16];

    public void Register<TOperation>(int id, IOperationCodec<TOperation> codec)
        where TOperation : struct, IOperation
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        var type = TypeIndex<IOperation, TOperation>.Value;
        if (type >= _byType.Length)
        {
            var capacity = Math.Max(type + 1, _byType.Length * 2);
            Array.Resize(ref _byType, capacity);
        }

        if (_byId.ContainsKey(id) || _byType[type] != null)
        {
            throw new InvalidOperationException($"Input codec {id} for {typeof(TOperation).Name} is already registered");
        }

        var entry = new CodecEntry<TOperation>(id, codec);
        _byType[type] = entry;
        _byId.Add(id, entry);
    }

    internal CodecEntry<TOperation> Find<TOperation>()
        where TOperation : struct, IOperation
    {
        var type = TypeIndex<IOperation, TOperation>.Value;
        if (type < _byType.Length && _byType[type] is CodecEntry<TOperation> entry)
        {
            return entry;
        }

        throw new InvalidOperationException($"No input codec for {typeof(TOperation).Name}");
    }

    internal CodecEntry Find(int id)
    {
        if (_byId.TryGetValue(id, out var entry))
        {
            return entry;
        }

        throw new InvalidOperationException($"No input codec with id {id}");
    }
}
