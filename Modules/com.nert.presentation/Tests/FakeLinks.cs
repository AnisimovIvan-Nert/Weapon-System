using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation.Tests;

internal readonly record struct ValueAddedEvent(SubjectId Target, int Delta) : ISubjectEvent;

internal readonly record struct LinkChangedEvent(SubjectId Target, SubjectId Child) : ISubjectEvent;

internal interface IValueAspect : IAspect
{
    int Value { get; }
}

internal sealed class ValueModel(SubjectId subject, int initial)
    : Model(subject)
    , IValueAspect
    , IEventHandler<ValueAddedEvent>
{
    private int _value = initial;

    public int Value => _value;

    public void Handle(Revision revision, in ValueAddedEvent @event) => Set(ref _value, _value + @event.Delta);
}

internal sealed class LinkModel
    : Model
    , IValueAspect
    , IEventHandler<LinkChangedEvent>
{
    private readonly ModelRegistry _registry;
    private Model.Handle<IValueAspect> _child;
    private int _childVersion;
    private int _value;

    public LinkModel(SubjectId holder, SubjectId child, ModelRegistry registry) : base(holder)
    {
        _registry = registry;
        _child = registry.Acquire<IValueAspect>(child);
        _childVersion = _child.Model.Version;
        _value = _child.Model.Value;
    }

    public int Value => _value;
    public SubjectId Child => _child.Model.Subject;

    public void Handle(Revision revision, in LinkChangedEvent @event)
    {
        var next = _registry.Acquire<IValueAspect>(@event.Child);
        _child.Dispose();
        _child = next;
        _childVersion = -1;
    }

    protected override void Compose()
    {
        var child = _child.Model;
        if (child.Version == _childVersion)
        {
            return;
        }

        _childVersion = child.Version;
        Set(ref _value, child.Value);
    }

    protected override void OnReleased()
    {
        _child.Dispose();
    }
}

internal sealed class FakeLinks
{
    private readonly Dictionary<SubjectId, int> _values = new();
    private readonly Dictionary<SubjectId, SubjectId> _links = new();

    public EventQueue Queue { get; } = new();

    public void Set(SubjectId child, int value) => _values[child] = value;

    public void Add(SubjectId child, int delta)
    {
        _values[child] += delta;
        Queue.Enqueue(new ValueAddedEvent(child, delta));
        Queue.Commit();
    }

    public void Link(SubjectId holder, SubjectId child)
    {
        _links[holder] = child;
        Queue.Enqueue(new LinkChangedEvent(holder, child));
        Queue.Commit();
    }

    public ModelRegistry CreateRegistry()
    {
        var registry = new ModelRegistry(Queue);
        registry.Register(_values.ContainsKey, subject => new ValueModel(subject, _values[subject]));
        registry.Register(_links.ContainsKey, holder => new LinkModel(holder, _links[holder], registry));
        return registry;
    }
}
