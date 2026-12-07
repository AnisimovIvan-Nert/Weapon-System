using System;

namespace Nert.Simulation;

public sealed class WorldClock
{
    internal WorldClock(int ticksPerSecond)
    {
        if (ticksPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        }

        TicksPerSecond = ticksPerSecond;
    }

    public int TicksPerSecond { get; }
    public long Tick { get; private set; }

    public int MillisecondsToTicks(int milliseconds) => (int)(((long)milliseconds * TicksPerSecond + 500) / 1000);

    internal void Advance() => Tick++;
}
