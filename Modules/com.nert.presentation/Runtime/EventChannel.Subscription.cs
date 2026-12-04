using System;
using Nert.Foundation;

namespace Nert.Presentation;

internal sealed partial class EventChannel<TEvent>
    where TEvent : struct, ISubjectEvent
{
    private sealed class Subscription(EventChannel<TEvent> channel, Action<TEvent> handler) : IDisposable
    {
        private bool _disposed;

        public void Invoke(TEvent @event)
        {
            if (!_disposed) handler(@event);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            channel._subscriptions = ArrayCopy.Remove(channel._subscriptions, this);
        }
    }
}
