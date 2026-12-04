using Nert.Presentation;

namespace Nert.Weapons;

public interface IModAspect : IAspect
{
    ModSnapshot Mod { get; }
}
