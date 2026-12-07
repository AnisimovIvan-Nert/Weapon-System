using System;
using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

internal static class WeaponStatsRules
{
    public const int MaxReloadPercent = 90;

    public static void Update(WorldContext world, SubjectId weapon)
    {
        var firearm = world.Components<Firearm>().Read(weapon);
        var mods = world.Components<AttachedMods>().Read(weapon);
        var speeds = world.Components<ReloadSpeed>();
        var suppressors = world.Components<Suppressor>();
        var percent = 0;
        var suppressed = false;

        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var mod = mods[(ModSlot)slot];
            if (mod == default)
            {
                continue;
            }

            if (speeds.Has(mod)) percent += speeds.Read(mod).Percent;
            if (suppressors.Has(mod)) suppressed = true;
        }

        var reduction = Math.Clamp(percent, 0, MaxReloadPercent);
        var reloadTicks = firearm.ReloadTicks * (100 - reduction) / 100;
        var next = new WeaponStats(reloadTicks, suppressed);
        var stats = world.Components<WeaponStats>();

        if (!stats.Has(weapon))
        {
            stats.Add(weapon, in next);
        }
        else if (stats.Read(weapon) != next)
        {
            stats.Write(weapon) = next;
        }
        else
        {
            return;
        }

        world.Events.Enqueue(new StatsChangedEvent(weapon, reloadTicks, suppressed));
    }
}
