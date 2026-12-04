using System;
using System.Collections.Generic;

namespace Nert.Presentation;

public abstract partial class Model<TSnapshot>
    where TSnapshot : struct
{
    private abstract class Watcher
    {
        public abstract void Check(TSnapshot snapshot);
    }

    private sealed class Watcher<TSlice>(
        Model<TSnapshot> owner,
        Func<TSnapshot, TSlice> select,
        Action<TSlice> onChanged)
        : Watcher, IDisposable
    {
        private TSlice _last;
        private bool _disposed;

        public void Start(TSnapshot snapshot)
        {
            _last = select(snapshot);
            onChanged(_last);
        }

        public override void Check(TSnapshot snapshot)
        {
            if (_disposed)
            {
                return;
            }

            var value = select(snapshot);
            if (EqualityComparer<TSlice>.Default.Equals(value, _last))
            {
                return;
            }

            _last = value;
            onChanged(value);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            owner._watchers = ArrayCopy.Remove<Watcher>(owner._watchers, this);
        }
    }
}
