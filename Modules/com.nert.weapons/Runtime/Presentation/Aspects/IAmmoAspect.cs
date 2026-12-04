using Nert.Presentation;

namespace Nert.Weapons;

public interface IAmmoAspect : IAspect
{
    AmmoSnapshot Ammo { get; }
}
