using Nert.Events;

namespace Nert.Weapons;

public interface IWeaponAction
{
    SubjectId Weapon { get; }
}
