using Nert.Foundation;

namespace Nert.Weapons;

public interface IWeaponModel
    : IAmmoAspect
    , IStatsAspect
    , IModsAspect
{
    SubjectId Magazine { get; }
}
