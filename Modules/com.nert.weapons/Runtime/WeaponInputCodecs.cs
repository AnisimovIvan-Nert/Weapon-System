using Nert.Simulation;

namespace Nert.Weapons;

public static class WeaponInputCodecs
{
    public const int Fire = 1;
    public const int StartReload = 2;
    public const int AttachMod = 3;
    public const int DetachMod = 4;
    public const int DespawnFirearm = 5;

    public static void Register(InputCodecs codecs)
    {
        codecs.Register(Fire, new WeaponActionCodec<FireOperation>(weapon => new FireOperation(weapon)));
        codecs.Register(StartReload, new WeaponActionCodec<StartReloadOperation>(weapon => new StartReloadOperation(weapon)));
        codecs.Register(AttachMod, new AttachModCodec());
        codecs.Register(DetachMod, new DetachModCodec());
        codecs.Register(DespawnFirearm, new WeaponActionCodec<DespawnFirearmOperation>(weapon => new DespawnFirearmOperation(weapon)));
    }
}
