using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Nert.Simulation;

internal static class TypeIndex<TFamily>
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    private static int _last = -1;

    public static int Allocate() => Interlocked.Increment(ref _last);
}

internal static class TypeIndex<TFamily, T>
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    public static readonly int Value = TypeIndex<TFamily>.Allocate();
}
