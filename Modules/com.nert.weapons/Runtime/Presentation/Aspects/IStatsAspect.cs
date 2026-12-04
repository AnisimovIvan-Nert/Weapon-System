using Nert.Presentation;

namespace Nert.Weapons;

public interface IStatsAspect : IAspect
{
    StatsSnapshot Stats { get; }
}
