using System;
using Nert.Simulation;

namespace Nert.Weapons;

public readonly record struct ContentId(ulong Value)
{
    public static ContentId Of(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException("Content key is empty", nameof(key));
        }

        var hash = StableHash.Of(key);
        return new ContentId(hash);
    }
}
