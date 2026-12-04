using System;

namespace Nert.Presentation;

public static class AspectExtensions
{
    public static IDisposable Observe<TAspect, TSlice>(this TAspect aspect, Func<TAspect, TSlice> select, Action<TSlice> onChanged)
        where TAspect : class, IAspect
    {
        if (aspect is not Model owner)
        {
            throw new ArgumentException($"{aspect.GetType().Name} does not derive from Model", nameof(aspect));
        }

        var watcher = new Model.Watcher<TAspect, TSlice>(owner, aspect, select, onChanged);
        return owner.Watch(watcher);
    }
}
