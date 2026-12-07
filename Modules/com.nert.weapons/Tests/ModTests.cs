using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class ModTests
{
    [Test]
    public void Attach_FromInventory_UpdatesStatsAndFreesSlot()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var funnel = fixture.AddMod(TestContent.Funnel);

        fixture.Firearms.Attach(pistol, funnel);
        fixture.Step();
        var attached = fixture.Firearms.ReadAttached(pistol, ModSlot.Magwell);
        var stored = fixture.Firearms.ReadSlot(fixture.Inventory, 0);
        var stats = fixture.Firearms.ReadStats(pistol);

        Assert.AreEqual(funnel, attached);
        Assert.AreEqual(default(Foundation.SubjectId), stored);
        Assert.AreEqual(new StatsSnapshot(2, false), stats);
    }

    [Test]
    public void Attach_OccupiedSlot_SwapsInOneRevision()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        var compensator = fixture.AddMod(TestContent.Compensator);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        fixture.Events.Dispatch(new NullSink());

        fixture.Firearms.Attach(pistol, compensator);
        fixture.Step();
        var log = new WeaponEventLog();
        fixture.Events.Dispatch(log);
        var attached = fixture.Firearms.ReadAttached(pistol, ModSlot.Muzzle);
        var stored = fixture.Firearms.ReadSlot(fixture.Inventory, 0);

        var expected = new[]
        {
            "@10 taken from 1", "@10 detached Suppressor", "@10 stats 3", "@10 stored in 0", "@10 attached Compensator"
        };
        Assert.AreEqual(expected, log.Entries);
        Assert.AreEqual(compensator, attached);
        Assert.AreEqual(suppressor, stored);
    }

    [Test]
    public void Attach_OccupiedSlotAndFullInventory_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        for (var i = 0; i < WeaponFixture.InventoryCapacity; i++)
        {
            fixture.AddSpare(1);
        }

        var compensator = fixture.Firearms.SpawnMod(TestContent.Compensator);
        fixture.Firearms.Attach(pistol, compensator);
        fixture.Step();
        var attached = fixture.Firearms.ReadAttached(pistol, ModSlot.Muzzle);
        var stats = fixture.Firearms.ReadStats(pistol);

        Assert.AreEqual(suppressor, attached);
        Assert.IsTrue(stats.Suppressed);
    }

    [Test]
    public void Attach_WhileReloading_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.StartReload(pistol);
        fixture.Step();

        fixture.Firearms.Attach(pistol, funnel);
        fixture.Step();
        var attached = fixture.Firearms.ReadAttached(pistol, ModSlot.Magwell);

        Assert.AreEqual(default(Foundation.SubjectId), attached);
    }

    [Test]
    public void Reload_WithFunnel_FinishesFaster()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Firearms.Attach(pistol, funnel);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.StartReload(pistol);
        fixture.Step();

        fixture.Step();
        var almost = fixture.Firearms.ReadAmmo(pistol);
        fixture.Step();
        var finished = fixture.Firearms.ReadAmmo(pistol);

        Assert.AreEqual(new AmmoSnapshot(6, 7, true), almost);
        Assert.AreEqual(new AmmoSnapshot(7, 7, false), finished);
    }

    [Test]
    public void Fire_WithSuppressor_MarksShotQuiet()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.Detach(pistol, ModSlot.Muzzle);
        fixture.Firearms.Fire(pistol);
        fixture.Step();

        var log = new WeaponEventLog();
        fixture.Events.Dispatch(log);
        var shots = log.Entries.FindAll(entry => entry.Contains("shot"));

        Assert.AreEqual(new[] { "@9 shot 6", "@11 shot 5 quiet", "@13 shot 4" }, shots);
    }

    [Test]
    public void StartReload_IgnoresModsInInventory()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        fixture.AddMod(TestContent.Suppressor);
        fixture.Firearms.Fire(pistol);
        fixture.Step();

        fixture.Firearms.StartReload(pistol);
        fixture.Step();
        var reloading = fixture.Firearms.IsReloading(pistol);

        Assert.IsFalse(reloading);
    }

    [Test]
    public void Despawn_FreesAttachedMods()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Firearms.Attach(pistol, funnel);
        fixture.Step();

        fixture.Firearms.Despawn(pistol);
        fixture.Step();
        var attached = fixture.World.Components<AttachedTo>();
        var stored = fixture.Firearms.Store(fixture.Inventory, funnel);

        Assert.AreEqual(0, attached.Count);
        Assert.IsTrue(stored.IsAccepted);
    }
}
