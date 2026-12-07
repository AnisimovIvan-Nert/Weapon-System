using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed partial class ComponentStore<TComponent> : IComponentStore
    where TComponent : struct
{
    private const int InitialCapacity = 16;

    private readonly Transaction _transaction;
    private int[] _sparse = new int[InitialCapacity];
    private SubjectId[] _subjects = new SubjectId[InitialCapacity];
    private TComponent[] _items = new TComponent[InitialCapacity];
    private int _count;
    private Change[] _changes = new Change[InitialCapacity];
    private int _changeCount;

    internal ComponentStore(Transaction transaction)
    {
        _transaction = transaction;
    }

    public int Count => _count;

    public void Add(SubjectId subject, in TComponent component)
    {
        EnsureSparse(subject.Index);
        var occupied = _sparse[subject.Index] - 1;
        if (occupied >= 0)
        {
            var owner = _subjects[occupied];
            throw owner == subject
                ? new InvalidOperationException($"Subject {subject} already has {typeof(TComponent).Name}")
                : new InvalidOperationException($"Subject {subject} is stale: {owner} has its {typeof(TComponent).Name}");
        }

        if (_count == _items.Length)
        {
            var capacity = _items.Length * 2;
            Array.Resize(ref _subjects, capacity);
            Array.Resize(ref _items, capacity);
        }

        var dense = _count;
        _subjects[dense] = subject;
        _items[dense] = component;
        _count++;
        _sparse[subject.Index] = _count;
        Record(ChangeKind.Added, subject, default, dense);
    }

    public bool Has(SubjectId subject) => Find(subject) >= 0;

    public ref readonly TComponent Read(SubjectId subject)
    {
        var dense = FindExisting(subject);
        return ref _items[dense];
    }

    public ref TComponent Write(SubjectId subject)
    {
        var dense = FindExisting(subject);
        Record(ChangeKind.Written, subject, _items[dense], dense);
        return ref _items[dense];
    }

    public bool Remove(SubjectId subject)
    {
        var dense = Find(subject);
        if (dense < 0)
        {
            return false;
        }

        Record(ChangeKind.Removed, subject, _items[dense], dense);

        var last = _count - 1;
        if (dense != last)
        {
            var moved = _subjects[last];
            _subjects[dense] = moved;
            _items[dense] = _items[last];
            _sparse[moved.Index] = dense + 1;
        }

        _subjects[last] = default;
        _items[last] = default;
        _sparse[subject.Index] = 0;
        _count = last;
        return true;
    }

    public SubjectId SubjectAt(int dense) => _subjects[dense];

    public ref readonly TComponent ValueAt(int dense) => ref _items[dense];

    void IUndoable.UndoLast()
    {
        var change = _changes[--_changeCount];
        _changes[_changeCount] = default;

        switch (change.Kind)
        {
            case ChangeKind.Added:
                UndoAdd(change);
                break;
            case ChangeKind.Written:
                _items[change.Dense] = change.Value;
                break;
            case ChangeKind.Removed:
                UndoRemove(change);
                break;
        }
    }

    void IUndoable.ClearUndo()
    {
        Array.Clear(_changes, 0, _changeCount);
        _changeCount = 0;
    }

    ulong IComponentStore.Digest()
    {
        if (_count == 0)
        {
            return 0;
        }

        var comparer = EqualityComparer<TComponent>.Default;
        var hash = StableHash.Mix(StableHash.Seed, StableTypeKey<TComponent>.Value);
        for (var i = 0; i < _count; i++)
        {
            var subject = _subjects[i];
            hash = StableHash.Mix(hash, subject.Index);
            hash = StableHash.Mix(hash, subject.Generation);
            hash = StableHash.Mix(hash, comparer.GetHashCode(_items[i]));
        }

        return hash;
    }

    private void Record(ChangeKind kind, SubjectId subject, in TComponent value, int dense)
    {
        if (!_transaction.Active)
        {
            return;
        }

        if (_changeCount == _changes.Length)
        {
            Array.Resize(ref _changes, _changes.Length * 2);
        }

        _changes[_changeCount++] = new Change(kind, subject, value, dense);
        _transaction.Record(this);
    }

    private void UndoAdd(in Change change)
    {
        _count--;
        _subjects[_count] = default;
        _items[_count] = default;
        _sparse[change.Subject.Index] = 0;
    }

    private void UndoRemove(in Change change)
    {
        var dense = change.Dense;
        if (dense != _count)
        {
            var moved = _subjects[dense];
            _subjects[_count] = moved;
            _items[_count] = _items[dense];
            _sparse[moved.Index] = _count + 1;
        }

        _subjects[dense] = change.Subject;
        _items[dense] = change.Value;
        _sparse[change.Subject.Index] = dense + 1;
        _count++;
    }

    private int FindExisting(SubjectId subject)
    {
        var dense = Find(subject);
        if (dense < 0)
        {
            throw new KeyNotFoundException($"Subject {subject} has no {typeof(TComponent).Name}");
        }

        return dense;
    }

    private int Find(SubjectId subject)
    {
        var index = subject.Index;
        if (index < 0 || index >= _sparse.Length)
        {
            return -1;
        }

        var dense = _sparse[index] - 1;
        if (dense < 0 || _subjects[dense] != subject)
        {
            return -1;
        }

        return dense;
    }

    private void EnsureSparse(int index)
    {
        if (index < _sparse.Length)
        {
            return;
        }

        var capacity = Math.Max(index + 1, _sparse.Length * 2);
        Array.Resize(ref _sparse, capacity);
    }
}
