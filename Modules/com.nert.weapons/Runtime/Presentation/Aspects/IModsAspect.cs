using Nert.Presentation;

namespace Nert.Weapons;

public interface IModsAspect : IAspect
{
    ModsSnapshot Mods { get; }

    bool TryReadMod(ModSlot slot, out ModSnapshot mod);
}
