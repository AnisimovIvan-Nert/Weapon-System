using System;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class Subjects
{
    private readonly SubjectPool _pool;
    private readonly ComponentRegistry _components;
    private readonly EventQueue _events;

    internal Subjects(SubjectPool pool, ComponentRegistry components, EventQueue events)
    {
        _pool = pool;
        _components = components;
        _events = events;
    }

    public int Count => _pool.Count;

    public SubjectId Create()
    {
        var subject = _pool.Create();
        _events.Enqueue(new SubjectCreatedEvent(subject));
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
    }
}
