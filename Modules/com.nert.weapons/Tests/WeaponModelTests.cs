using System;
using System.Collections.Generic;
using Nert.Foundation;
using Nert.Presentation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class WeaponModelTests
{
    [Test]
    public void Acquire_StartsFromSimulationState()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        fixture.Commands.Fire(pistol);
        fixture.Step();

        using var weaponHandle = fixture.Models.Acquire<IWeaponModel>(pistol);
        fixture.Models.Update();

        Assert.AreEqual(new AmmoSnapshot(6, 7, false), weaponHandle.Model.Ammo);
        Assert.AreEqual(fixture.Loaded, weaponHandle.Model.Magazine);
    }

    [Test]
    public void Update_FollowsShotsAndReload()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        using var ammoHandle = fixture.Models.Acquire<IAmmoAspect>(pistol);
        var log = new List<string>();
        using var rounds = ammoHandle.Model.Observe(weapon => weapon.Ammo.Rounds, value => log.Add($"rounds {value}"));
        using var busy = ammoHandle.Model.Observe(weapon => weapon.Ammo.Reloading, value => log.Add($"busy {value}"));
        using var shots = ammoHandle.Model.On<ShotFiredEvent>(shot => log.Add($"shot {shot.RoundsLeft}"));

        fixture.Commands.Fire(pistol);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Models.Update();
        fixture.Commands.StartReload(pistol);
        fixture.Step();
        fixture.Models.Update();
        fixture.Step(WeaponFixture.ReloadTicks);
        fixture.Models.Update();

        var expected = new[]
        {
            "rounds 7", "busy False",
            "rounds 5", "shot 6", "shot 5",
            "busy True",
            "rounds 7", "busy False"
        };
        Assert.AreEqual(expected, log);
    }

    [Test]
    public void Reload_SwitchesToInsertedMagazineModel()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var spare = fixture.AddSpare(7);
        using var weaponHandle = fixture.Models.Acquire<IWeaponModel>(pistol);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step(WeaponFixture.ReloadTicks + 1);
        fixture.Models.Update();

        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Models.Update();
        var models = fixture.Models.Count;

        Assert.AreEqual(spare, weaponHandle.Model.Magazine);
        Assert.AreEqual(new AmmoSnapshot(6, 7, false), weaponHandle.Model.Ammo);
        Assert.AreEqual(2, models);
    }

    [Test]
    public void Update_AfterWarmUp_DoesNotAllocate()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(4000, 0);
        fixture.AddSpare(0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Commands.Attach(pistol, suppressor);
        fixture.Step();
        using var ammoHandle = fixture.Models.Acquire<IAmmoAspect>(pistol);
        using var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        using var modsHandle = fixture.Models.Acquire<IModsAspect>(pistol);
        using var statsHandle = fixture.Models.Acquire<IStatsAspect>(pistol);
        var observed = 0;
        var shots = 0;
        using var rounds = ammoHandle.Model.Observe(weapon => weapon.Ammo.Rounds, _ => observed++);
        using var shotsSubscription = ammoHandle.Model.On<ShotFiredEvent>(shot =>
        {
            if (shot.Suppressed) shots++;
        });
        RunCycles(fixture, pistol, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunCycles(fixture, pistol, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
        Assert.AreEqual((8 + 1000) * 3, shots);
        Assert.Greater(observed, 1000);
    }

    private static void RunCycles(WeaponFixture fixture, SubjectId pistol, int cycles)
    {
        for (var i = 0; i < cycles; i++)
        {
            fixture.Commands.Fire(pistol);
            fixture.Commands.Fire(pistol);
            fixture.Commands.Fire(pistol);
            fixture.Step();
            fixture.Models.Update();
            fixture.Commands.StartReload(pistol);
            fixture.Step();
            fixture.Models.Update();
        }
    }
}
