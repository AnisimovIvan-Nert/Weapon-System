using System;
using Nert.Foundation;

namespace Nert.Presentation;

public abstract partial class Model
{
    public sealed class Handle<TAspect> : IDisposable
        where TAspect : class, IAspect
    {
        private readonly ModelRegistry _registry;
        private bool _disposed;

        internal Handle(ModelRegistry registry, TAspect model)
        {
            _registry = registry;
            Model = model;
        }

        public TAspect Model { get; }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _registry.Release(Model.Subject);
        }
    }
}
