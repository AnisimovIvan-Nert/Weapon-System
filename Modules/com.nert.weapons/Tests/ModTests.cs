using Nert.Foundation;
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

        fixture.Commands.Attach(pistol, funnel);
        fixture.Step();
        var attached = fixture.Reader.ReadAttached(pistol, ModSlot.Magwell);
        var stored = fixture.Reader.ReadSlot(fixture.Inventory, 0);
        var stats = fixture.Reader.ReadStats(pistol);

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
        fixture.Commands.Attach(pistol, suppressor);
        fixture.Step();
        fixture.Events.Dispatch(new NullReceiver());

        fixture.Commands.Attach(pistol, compensator);
        fixture.Step();
        var log = new WeaponEventLog();
        fixture.Events.Dispatch(log);
        var attached = fixture.Reader.ReadAttached(pistol, ModSlot.Muzzle);
        var stored = fixture.Reader.ReadSlot(fixture.Inventory, 0);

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
        fixture.Commands.Attach(pistol, suppressor);
        fixture.Step();
        for (var i = 0; i < WeaponFixture.InventoryCapacity; i++)
        {
            fixture.AddSpare(1);
        }

        var compensator = fixture.Spawner.SpawnMod(TestContent.Compensator);
        fixture.Commands.Attach(pistol, compensator);
        fixture.Step();
        var attached = fixture.Reader.ReadAttached(pistol, ModSlot.Muzzle);
        var stats = fixture.Reader.ReadStats(pistol);

        Assert.AreEqual(suppressor, attached);
        Assert.IsTrue(stats.Suppressed);
    }

    [Test]
    public void Attach_WhileReloading_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step();

        fixture.Commands.Attach(pistol, funnel);
        fixture.Step();
        var attached = fixture.Reader.ReadAttached(pistol, ModSlot.Magwell);

        Assert.AreEqual(default(Foundation.SubjectId), attached);
    }

    [Test]
    public void Reload_WithFunnel_FinishesFaster()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Commands.Attach(pistol, funnel);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step();

        fixture.Step();
        var almost = fixture.Reader.ReadAmmo(pistol);
        fixture.Step();
        var finished = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(new AmmoSnapshot(6, 7, true), almost);
        Assert.AreEqual(new AmmoSnapshot(7, 7, false), finished);
    }

    [Test]
    public void Fire_WithSuppressor_MarksShotQuiet()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.Attach(pistol, suppressor);
        fixture.Step();
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.Detach(pistol, ModSlot.Muzzle);
        fixture.Commands.Fire(pistol);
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
        fixture.Commands.Fire(pistol);
        fixture.Step();

        fixture.Commands.StartReload(pistol);
        fixture.Step();
        var reloading = fixture.Reader.IsReloading(pistol);

        Assert.IsFalse(reloading);
    }

    [Test]
    public void AttachedMods_CoversEveryModSlot()
    {
        var mods = new AttachedMods();
        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var mod = new SubjectId(slot + 1, 1);
            mods = mods.With((ModSlot)slot, mod);
        }

        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var expected = new SubjectId(slot + 1, 1);
            Assert.AreEqual(expected, mods[(ModSlot)slot]);
        }
    }

    [Test]
    public void Despawn_FreesAttachedMods()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Commands.Attach(pistol, funnel);
        fixture.Step();

        fixture.Commands.Despawn(pistol);
        fixture.Step();
        var attached = fixture.World.Components<AttachedTo>();
        var attachedMods = fixture.World.Components<AttachedMods>();
        var stored = fixture.Spawner.Store(fixture.Inventory, funnel);

        Assert.AreEqual(0, attached.Count);
        Assert.AreEqual(0, attachedMods.Count);
        Assert.IsTrue(stored.IsAccepted);
    }
}
