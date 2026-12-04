using System.Diagnostics.CodeAnalysis;

namespace Nert.Simulation;

public static class StableTypeKey<T>
{
    [SuppressMessage("ReSharper", "StaticMemberInGenericType")]
    public static readonly ulong Value = StableHash.Of(typeof(T).FullName);
}
