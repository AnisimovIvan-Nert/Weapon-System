using System;
using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct AttachedMods(SubjectId Muzzle, SubjectId Magwell)
{
    public SubjectId this[ModSlot slot] => slot switch
    {
        ModSlot.Muzzle => Muzzle,
        ModSlot.Magwell => Magwell,
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };

    public AttachedMods With(ModSlot slot, SubjectId mod) => slot switch
    {
        ModSlot.Muzzle => this with { Muzzle = mod },
        ModSlot.Magwell => this with { Magwell = mod },
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };
}
