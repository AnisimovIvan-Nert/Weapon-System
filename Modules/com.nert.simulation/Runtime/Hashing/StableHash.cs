namespace Nert.Simulation;

public static class StableHash
{
    public const ulong Seed = 14695981039346656037;

    private const ulong Prime = 1099511628211;

    public static ulong Mix(ulong hash, ulong value)
    {
        hash ^= value;
        hash *= Prime;
        hash ^= hash >> 32;
        return hash;
    }

    public static ulong Mix(ulong hash, long value) => Mix(hash, (ulong)value);

    public static ulong Mix(ulong hash, int value) => Mix(hash, (ulong)(uint)value);

    public static ulong Of(string text)
    {
        var hash = Seed;
        for (var i = 0; i < text.Length; i++)
        {
            hash ^= text[i];
            hash *= Prime;
        }

        return hash;
    }
}
