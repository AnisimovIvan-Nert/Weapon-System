using System;
using Nert.Foundation;

namespace Nert.Presentation;

public abstract partial class Model
{
    public sealed class Handle<TModel> : IDisposable
        where TModel : Model
    {
        private readonly ModelRegistry _registry;
        private readonly (SubjectId Subject, Type Type) _key;
        private bool _disposed;

        internal Handle(ModelRegistry registry, (SubjectId Subject, Type Type) key, TModel model)
        {
            _registry = registry;
            _key = key;
            Model = model;
        }

        public TModel Model { get; }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _registry.Release(_key);
        }
    }
}
