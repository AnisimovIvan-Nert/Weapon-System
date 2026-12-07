using Nert.Events;

namespace Nert.Weapons;

public interface IWeaponModel
    : IAmmoAspect
    , IStatsAspect
    , IModsAspect
{
    SubjectId Magazine { get; }
}
