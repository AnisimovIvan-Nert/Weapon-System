using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation;

public sealed partial class ModelRegistry(EventQueue queue) : IEventReceiver
{
    private readonly List<Factory> _factories = [];
    private readonly Dictionary<SubjectId, Entry> _entries = new();
    private readonly EventJournal _journal = new();
    private Model[] _models = [];

    public int Count => _models.Length;

    public void Register<TModel>(Func<SubjectId, bool> accepts, Func<SubjectId, TModel> create)
        where TModel : Model
    {
        var factory = new Factory(accepts, create);
        _factories.Add(factory);
    }

    public Model.Handle<TAspect> Acquire<TAspect>(SubjectId subject)
        where TAspect : class, IAspect
    {
        if (!_entries.TryGetValue(subject, out var entry))
        {
            var model = Create(subject);
            entry = new Entry(model);
            _entries.Add(subject, entry);
            _models = ArrayCopy.Add(_models, model);
        }

        if (entry.Model is not TAspect aspect)
        {
            if (entry.References == 0) Remove(entry);

            throw new InvalidOperationException($"{entry.Model.GetType().Name} of {subject} is not {typeof(TAspect).Name}");
        }

        entry.References++;
        return new Model.Handle<TAspect>(this, aspect);
    }

    public void Update()
    {
        try
        {
            queue.Dispatch(this);

            var models = _models;
            for (var i = 0; i < models.Length; i++)
            {
                models[i].NotifyObservers();
            }

            _journal.Deliver();
        }
        finally
        {
            _journal.Clear();
        }
    }

    void IEventReceiver.Receive<TEvent>(Revision revision, in TEvent @event)
    {
        if (_entries.TryGetValue(@event.Target, out var entry)) entry.Model.Stage(revision, in @event, _journal);
    }

    internal void Release(SubjectId subject)
    {
        var entry = _entries[subject];
        if (--entry.References > 0)
        {
            return;
        }

        Remove(entry);
    }

    private Model Create(SubjectId subject)
    {
        for (var i = 0; i < _factories.Count; i++)
        {
            var factory = _factories[i];
            if (!factory.Accepts(subject))
            {
                continue;
            }

            var model = factory.Create(subject);
            model.Seed = queue.Revision;
            return model;
        }

        throw new InvalidOperationException($"No model is registered for {subject}");
    }

    private void Remove(Entry entry)
    {
        _entries.Remove(entry.Model.Subject);
        _models = ArrayCopy.Remove(_models, entry.Model);
        entry.Model.Release();
    }
}
