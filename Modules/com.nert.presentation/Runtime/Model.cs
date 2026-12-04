using System;
using Nert.Foundation;

namespace Nert.Presentation;

public abstract partial class Model(SubjectId subject)
{
    public SubjectId Subject { get; } = subject;
    public int Version { get; private protected set; }

    internal Revision Seed { get; set; }
    internal bool IsReleased { get; private set; }

    internal abstract void Stage<TEvent>(Revision revision, in TEvent @event, EventJournal journal)
        where TEvent : struct, ISubjectEvent;

    internal abstract void NotifyObservers();

    internal void Release()
    {
        IsReleased = true;
        OnReleased();
    }

    protected virtual void OnReleased()
    {
    }
}

public abstract partial class Model<TSnapshot>(SubjectId subject, TSnapshot initial) : Model(subject)
    where TSnapshot : struct
{
    private TSnapshot _current = initial;
    private bool _changed;
    private Watcher[] _watchers = Array.Empty<Watcher>();
    private EventChannel[] _channels = Array.Empty<EventChannel>();

    public TSnapshot Current
    {
        get => _current;
        protected set
        {
            _current = value;
            _changed = true;
            Version++;
        }
    }

    public IDisposable Observe<TSlice>(Func<TSnapshot, TSlice> select, Action<TSlice> onChanged)
    {
        var watcher = new Watcher<TSlice>(this, select, onChanged);
        _watchers = ArrayCopy.Add(_watchers, watcher);
        watcher.Start(_current);
        return watcher;
    }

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

    internal override void Stage<TEvent>(Revision revision, in TEvent @event, EventJournal journal)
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

    internal override void NotifyObservers()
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
            watchers[i].Check(_current);
        }
    }

    protected virtual void Compose()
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
