using System;
using Nert.Foundation;

namespace Nert.Presentation;

internal abstract class EventChannel
{
    public abstract void Deliver(int index);

    public abstract void Clear();
}

internal sealed partial class EventChannel<TEvent> : EventChannel
    where TEvent : struct, ISubjectEvent
{
    private const int InitialCapacity = 4;

    private Subscription[] _subscriptions = [];
    private TEvent[] _pending = new TEvent[InitialCapacity];
    private int _count;

    public bool HasSubscribers => _subscriptions.Length > 0;

    public IDisposable Subscribe(Action<TEvent> handler)
    {
        var subscription = new Subscription(this, handler);
        _subscriptions = ArrayCopy.Add(_subscriptions, subscription);
        return subscription;
    }

    public int Add(in TEvent @event)
    {
        if (_count == _pending.Length)
        {
            Array.Resize(ref _pending, _pending.Length * 2);
        }

        _pending[_count] = @event;
        return _count++;
    }

    public override void Deliver(int index)
    {
        var subscriptions = _subscriptions;
        for (var i = 0; i < subscriptions.Length; i++)
        {
            subscriptions[i].Invoke(_pending[index]);
        }
    }

    public override void Clear()
    {
        if (_count == 0)
        {
            return;
        }

        Array.Clear(_pending, 0, _count);
        _count = 0;
    }
}
