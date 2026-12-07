using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Nert.Foundation;

[SuppressMessage("ReSharper", "UnusedTypeParameter")]
public static class TypeIndex<TBase>
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    private static int _last = -1;

    public static int Allocate() => Interlocked.Increment(ref _last);
}

[SuppressMessage("ReSharper", "UnusedTypeParameter")]
public static class TypeIndex<TBase, TDerived>
    where TDerived : TBase
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    public static readonly int Value = TypeIndex<TBase>.Allocate();
}
