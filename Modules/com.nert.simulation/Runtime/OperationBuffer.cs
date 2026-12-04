using System;

namespace Nert.Simulation;

internal interface IOperationBuffer
{
    void Execute(int index, World world);
    void Clear();
}

internal sealed class OperationBuffer<T> : IOperationBuffer
    where T : struct, IOperation
{
    private const int InitialCapacity = 8;

    private T[] _items = new T[InitialCapacity];
    private int _count;

    public int Add(in T operation)
    {
        if (_count == _items.Length)
        {
            Array.Resize(ref _items, _items.Length * 2);
        }

        _items[_count] = operation;
        return _count++;
    }

    public void Execute(int index, World world)
    {
        world.ExecuteScheduled(ref _items[index]);
    }

    public void Clear()
    {
        Array.Clear(_items, 0, _count);
        _count = 0;
    }
}
