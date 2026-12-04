using System;

namespace Nert.Simulation;

internal sealed class Transaction
{
    private const int InitialCapacity = 16;

    private IUndoable[] _journal = new IUndoable[InitialCapacity];
    private int _count;

    public bool Active { get; private set; }

    public void Begin()
    {
        Active = true;
    }

    public void Record(IUndoable target)
    {
        if (_count == _journal.Length)
        {
            Array.Resize(ref _journal, _journal.Length * 2);
        }

        _journal[_count++] = target;
    }

    public void Commit()
    {
        Active = false;
        for (var i = 0; i < _count; i++)
        {
            _journal[i].ClearUndo();
        }

        Clear();
    }

    public void Rollback()
    {
        Active = false;
        for (var i = _count - 1; i >= 0; i--)
        {
            _journal[i].UndoLast();
        }

        Clear();
    }

    private void Clear()
    {
        Array.Clear(_journal, 0, _count);
        _count = 0;
    }
}
