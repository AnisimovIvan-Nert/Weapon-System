using System;
using System.Collections.Generic;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class AmmoAspectTests
{
    [Test]
    public void Acquire_StartsFromSimulationState()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        fixture.Firearms.Fire(pistol);
        fixture.Step();

        using var ammoHandle = fixture.Models.Acquire<AmmoAspect>(pistol);
        fixture.Models.Update();

        Assert.AreEqual(new AmmoSnapshot(6, 7, false), ammoHandle.Model.Current);
        Assert.AreEqual(fixture.Loaded, ammoHandle.Model.Magazine);
    }

    [Test]
    public void Update_FollowsShotsAndReload()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        using var ammoHandle = fixture.Models.Acquire<AmmoAspect>(pistol);
        var log = new List<string>();
        using var rounds = ammoHandle.Model.Observe(ammo => ammo.Rounds, value => log.Add($"rounds {value}"));
        using var busy = ammoHandle.Model.Observe(ammo => ammo.Reloading, value => log.Add($"busy {value}"));
        using var shots = ammoHandle.Model.On<ShotFiredEvent>(shot => log.Add($"shot {shot.RoundsLeft}"));

        fixture.Firearms.Fire(pistol);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Models.Update();
        fixture.Firearms.StartReload(pistol);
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
        using var ammoHandle = fixture.Models.Acquire<AmmoAspect>(pistol);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.StartReload(pistol);
        fixture.Step(WeaponFixture.ReloadTicks + 1);
        fixture.Models.Update();

        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Models.Update();
        var models = fixture.Models.Count;

        Assert.AreEqual(spare, ammoHandle.Model.Magazine);
        Assert.AreEqual(new AmmoSnapshot(6, 7, false), ammoHandle.Model.Current);
        Assert.AreEqual(2, models);
    }

    [Test]
    public void Update_AfterWarmUp_DoesNotAllocate()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(4000, 0);
        fixture.AddSpare(0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        using var ammoHandle = fixture.Models.Acquire<AmmoAspect>(pistol);
        using var inventoryHandle = fixture.Models.Acquire<InventoryModel>(fixture.Inventory);
        using var modsHandle = fixture.Models.Acquire<ModsModel>(pistol);
        using var statsHandle = fixture.Models.Acquire<StatsAspect>(pistol);
        var observed = 0;
        var shots = 0;
        using var rounds = ammoHandle.Model.Observe(ammo => ammo.Rounds, _ => observed++);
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
            fixture.Firearms.Fire(pistol);
            fixture.Firearms.Fire(pistol);
            fixture.Firearms.Fire(pistol);
            fixture.Step();
            fixture.Models.Update();
            fixture.Firearms.StartReload(pistol);
            fixture.Step();
            fixture.Models.Update();
        }
    }
}
