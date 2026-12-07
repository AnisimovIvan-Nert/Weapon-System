using System;
using Nert.Foundation;

namespace Nert.Simulation;

internal sealed partial class SubjectPool(Transaction transaction) : IUndoable
{
    private const int InitialCapacity = 16;

    private int[] _generations = new int[InitialCapacity];
    private int[] _free = new int[InitialCapacity];
    private int _freeCount;
    private int _allocated;
    private Change[] _changes = new Change[InitialCapacity];
    private int _changeCount;

    public int Count => _allocated - _freeCount;

    public SubjectId Create()
    {
        int index;
        var reused = _freeCount > 0;
        if (reused)
        {
            index = _free[--_freeCount];
        }
        else
        {
            index = _allocated++;
            EnsureCapacity(_allocated);
            _generations[index] = 1;
        }

        Record(ChangeKind.Added, index, reused);
        return new SubjectId(index, _generations[index]);
    }

    public bool IsAlive(SubjectId subject)
    {
        var index = subject.Index;
        return index >= 0 && index < _allocated && _generations[index] == subject.Generation;
    }

    public void Destroy(SubjectId subject)
    {
        _generations[subject.Index]++;
        _free[_freeCount++] = subject.Index;
        Record(ChangeKind.Removed, subject.Index, false);
    }

    public ulong Digest(ulong hash)
    {
        hash = StableHash.Mix(hash, _allocated);
        for (var i = 0; i < _allocated; i++)
        {
            hash = StableHash.Mix(hash, _generations[i]);
        }

        for (var i = 0; i < _freeCount; i++)
        {
            hash = StableHash.Mix(hash, _free[i]);
        }

        return hash;
    }

    void IUndoable.UndoLast()
    {
        var change = _changes[--_changeCount];
        if (change.Kind == ChangeKind.Removed)
        {
            _freeCount--;
            _generations[change.Index]--;
        }
        else if (change.Reused)
        {
            _free[_freeCount++] = change.Index;
        }
        else
        {
            _allocated--;
            _generations[change.Index] = 0;
        }
    }

    void IUndoable.ClearUndo()
    {
        _changeCount = 0;
    }

    private void Record(ChangeKind kind, int index, bool reused)
    {
        if (!transaction.Active)
        {
            return;
        }

        if (_changeCount == _changes.Length)
        {
            Array.Resize(ref _changes, _changes.Length * 2);
        }

        _changes[_changeCount++] = new Change(kind, index, reused);
        transaction.Record(this);
    }

    private void EnsureCapacity(int count)
    {
        if (count <= _generations.Length)
        {
            return;
        }

        var capacity = _generations.Length * 2;
        Array.Resize(ref _generations, capacity);
        Array.Resize(ref _free, capacity);
    }
}
