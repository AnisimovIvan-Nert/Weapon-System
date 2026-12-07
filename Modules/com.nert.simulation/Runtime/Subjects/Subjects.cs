using System;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class Subjects
{
    private readonly SubjectPool _pool;
    private readonly ComponentRegistry _components;
    private readonly EventQueue _events;
    private readonly Transaction _transaction;

    internal Subjects(SubjectPool pool, ComponentRegistry components, EventQueue events, Transaction transaction)
    {
        _pool = pool;
        _components = components;
        _events = events;
        _transaction = transaction;
    }

    public int Count => _pool.Count;

    public SubjectId Create()
    {
        var subject = _pool.Create();
        _events.Enqueue(new SubjectCreatedEvent(subject));
        CommitOutsideOperation();
        return subject;
    }

    public bool IsAlive(SubjectId subject) => _pool.IsAlive(subject);

    public void Destroy(SubjectId subject)
    {
        if (!IsAlive(subject))
        {
            throw new InvalidOperationException($"Subject {subject} is not alive");
        }

        _components.RemoveAll(subject);
        _pool.Destroy(subject);
        _events.Enqueue(new SubjectDestroyedEvent(subject));
        CommitOutsideOperation();
    }

    private void CommitOutsideOperation()
    {
        if (!_transaction.Active) _events.Commit();
    }
}
