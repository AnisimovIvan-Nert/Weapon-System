using System;
using System.Collections.Generic;

namespace Nert.Presentation;

public abstract partial class Model
{
    internal abstract class Watcher(Model owner) : IDisposable
    {
        protected bool IsDisposed { get; private set; }

        public abstract void Start();

        public abstract void Check();

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            owner._watchers = ArrayCopy.Remove(owner._watchers, this);
        }
    }

    internal sealed class Watcher<TAspect, TSlice>(
        Model owner,
        TAspect aspect,
        Func<TAspect, TSlice> select,
        Action<TSlice> onChanged)
        : Watcher(owner)
    {
        private TSlice _last;

        public override void Start()
        {
            _last = select(aspect);
            onChanged(_last);
        }

        public override void Check()
        {
            if (IsDisposed)
            {
                return;
            }

            var value = select(aspect);
            if (EqualityComparer<TSlice>.Default.Equals(value, _last))
            {
                return;
            }

            _last = value;
            onChanged(value);
        }
    }
}
