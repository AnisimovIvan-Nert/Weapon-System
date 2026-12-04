using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation;

public sealed partial class ModelRegistry(EventQueue queue) : IEventSink
{
    private readonly Dictionary<Type, Func<SubjectId, Model>> _factories = new();
    private readonly Dictionary<(SubjectId Subject, Type Type), Entry> _entries = new();
    private readonly Dictionary<SubjectId, Model[]> _bySubject = new();
    private readonly EventJournal _journal = new();
    private Model[] _models = [];

    public int Count => _models.Length;

    public void Register<TModel>(Func<SubjectId, TModel> factory)
        where TModel : Model
    {
        _factories.Add(typeof(TModel), factory);
    }

    public Model.Handle<TModel> Acquire<TModel>(SubjectId subject)
        where TModel : Model
    {
        var key = (subject, typeof(TModel));
        if (!_entries.TryGetValue(key, out var entry))
        {
            var model = Create(typeof(TModel), subject);
            entry = new Entry(model);
            _entries.Add(key, entry);
            Attach(model);
        }

        entry.References++;
        return new Model.Handle<TModel>(this, key, (TModel)entry.Model);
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

    void IEventSink.Receive<TEvent>(Revision revision, in TEvent @event)
    {
        if (!_bySubject.TryGetValue(@event.Target, out var models))
        {
            return;
        }

        for (var i = 0; i < models.Length; i++)
        {
            models[i].Stage(revision, in @event, _journal);
        }
    }

    internal void Release((SubjectId Subject, Type Type) key)
    {
        var entry = _entries[key];
        if (--entry.References > 0)
        {
            return;
        }

        _entries.Remove(key);
        Detach(entry.Model);
    }

    private Model Create(Type type, SubjectId subject)
    {
        if (!_factories.TryGetValue(type, out var factory))
        {
            throw new InvalidOperationException($"Model {type.Name} is not registered");
        }

        var model = factory(subject);
        model.Seed = queue.Revision;
        return model;
    }

    private void Attach(Model model)
    {
        if (!_bySubject.TryGetValue(model.Subject, out var models)) models = [];

        _bySubject[model.Subject] = ArrayCopy.Add(models, model);
        _models = ArrayCopy.Add(_models, model);
    }

    private void Detach(Model model)
    {
        var models = ArrayCopy.Remove(_bySubject[model.Subject], model);
        if (models.Length == 0) _bySubject.Remove(model.Subject);
        else _bySubject[model.Subject] = models;

        _models = ArrayCopy.Remove(_models, model);
        model.Release();
    }
}
