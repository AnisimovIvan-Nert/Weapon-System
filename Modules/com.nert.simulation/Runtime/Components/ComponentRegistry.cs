using System;
using Nert.Foundation;

namespace Nert.Simulation;

internal sealed class ComponentRegistry(Transaction transaction)
{
    private const int InitialCapacity = 16;

    private IComponentStore[] _stores = new IComponentStore[InitialCapacity];

    public ComponentStore<TComponent> Get<TComponent>()
        where TComponent : struct
    {
        var id = TypeIndex<IComponentStore, ComponentStore<TComponent>>.Value;
        if (id >= _stores.Length)
        {
            var capacity = Math.Max(id + 1, _stores.Length * 2);
            Array.Resize(ref _stores, capacity);
        }

        if (_stores[id] is ComponentStore<TComponent> existing) return existing;

        var store = new ComponentStore<TComponent>(transaction);
        _stores[id] = store;
        return store;
    }

    public void RemoveAll(SubjectId subject)
    {
        var stores = _stores;
        for (var i = 0; i < stores.Length; i++)
        {
            stores[i]?.Remove(subject);
        }
    }

    public ulong Digest()
    {
        var digest = 0UL;
        var stores = _stores;
        for (var i = 0; i < stores.Length; i++)
        {
            var store = stores[i];
            if (store != null) digest += store.Digest();
        }

        return digest;
    }
}
