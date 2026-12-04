using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Nert.Foundation;

internal static class EventTypeId
{
    private static int _last = -1;

    public static int Allocate() => Interlocked.Increment(ref _last);
}

internal static class EventTypeId<T>
    where T : struct, ISubjectEvent
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    public static readonly int Value = EventTypeId.Allocate();
}