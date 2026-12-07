using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Presentation;

public abstract partial class Model(SubjectId subject) : IAspect
{
    private Watcher[] _watchers = [];
    private EventChannel[] _channels = [];
    private bool _changed;

    public SubjectId Subject { get; } = subject;
    public int Version { get; private set; }

    internal Revision Seed { get; set; }
    internal bool IsReleased { get; private set; }

    public IDisposable On<TEvent>(Action<TEvent> handler)
        where TEvent : struct, ISubjectEvent
    {
        var channel = FindChannel<TEvent>();
        if (channel == null)
        {
            channel = new EventChannel<TEvent>();
            _channels = ArrayCopy.Add<EventChannel>(_channels, channel);
        }

        return channel.Subscribe(handler);
    }

    internal IDisposable Watch(Watcher watcher)
    {
        _watchers = ArrayCopy.Add(_watchers, watcher);
        watcher.Start();
        return watcher;
    }

    internal void Stage<TEvent>(Revision revision, in TEvent @event, EventJournal journal)
        where TEvent : struct, ISubjectEvent
    {
        if (IsReleased || revision <= Seed)
        {
            return;
        }

        if (this is IEventHandler<TEvent> handler) handler.Handle(revision, in @event);

        var channel = FindChannel<TEvent>();
        if (channel is not { HasSubscribers: true })
        {
            return;
        }

        var index = channel.Add(in @event);
        journal.Add(channel, index);
    }

    internal void NotifyObservers()
    {
        if (IsReleased)
        {
            return;
        }

        Compose();
        if (!_changed)
        {
            return;
        }

        _changed = false;
        var watchers = _watchers;
        for (var i = 0; i < watchers.Length; i++)
        {
            watchers[i].Check();
        }
    }

    internal void Release()
    {
        IsReleased = true;
        OnReleased();
    }

    protected void Set<TValue>(ref TValue field, TValue value)
    {
        if (EqualityComparer<TValue>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        _changed = true;
        Version++;
    }

    protected virtual void Compose()
    {
    }

    protected virtual void OnReleased()
    {
    }

    private EventChannel<TEvent> FindChannel<TEvent>()
        where TEvent : struct, ISubjectEvent
    {
        var channels = _channels;
        for (var i = 0; i < channels.Length; i++)
        {
            if (channels[i] is EventChannel<TEvent> channel)
            {
                return channel;
            }
        }

        return null;
    }
}
