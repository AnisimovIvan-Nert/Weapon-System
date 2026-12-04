using System.Collections.Generic;
using Nert.Presentation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class ModModelTests
{
    [Test]
    public void Swap_UpdatesModsStatsAndInventory()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        var compensator = fixture.AddMod(TestContent.Compensator);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        using var modsHandle = fixture.Models.Acquire<IModsAspect>(pistol);
        using var statsHandle = fixture.Models.Acquire<IStatsAspect>(pistol);
        using var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        var log = new List<string>();
        using var quiet = statsHandle.Model.Observe(weapon => weapon.Stats.Suppressed, value => log.Add($"quiet {value}"));

        fixture.Firearms.Attach(pistol, compensator);
        fixture.Step();
        fixture.Models.Update();
        var mounted = modsHandle.Model.TryReadMod(ModSlot.Muzzle, out var muzzle);
        var stored = inventoryHandle.Model.TryReadItem(0, out var item);

        Assert.IsTrue(mounted);
        Assert.AreEqual(new ModSnapshot(TestContent.Compensator.Id, ModSlot.Muzzle), muzzle);
        Assert.AreEqual(new ModsSnapshot(1, 2), modsHandle.Model.Mods);
        Assert.IsTrue(stored);
        Assert.AreEqual(new SlotSnapshot(ItemKind.Mod, default, new ModSnapshot(TestContent.Suppressor.Id, ModSlot.Muzzle)), item);
        Assert.AreEqual(new[] { "quiet True", "quiet False" }, log);
    }

    [Test]
    public void Stats_FollowReloadSpeed()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var funnel = fixture.AddMod(TestContent.Funnel);
        using var statsHandle = fixture.Models.Acquire<IStatsAspect>(pistol);
        var log = new List<int>();
        using var ticks = statsHandle.Model.Observe(weapon => weapon.Stats.ReloadTicks, log.Add);

        fixture.Firearms.Attach(pistol, funnel);
        fixture.Step();
        fixture.Models.Update();
        fixture.Firearms.Detach(pistol, ModSlot.Magwell);
        fixture.Step();
        fixture.Models.Update();

        Assert.AreEqual(new[] { 3, 2, 3 }, log);
    }

    [Test]
    public void Dispose_ReleasesItemModels()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.AddMod(TestContent.Compensator);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();

        var modsHandle = fixture.Models.Acquire<IModsAspect>(pistol);
        var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        var acquired = fixture.Models.Count;
        modsHandle.Dispose();
        inventoryHandle.Dispose();
        var released = fixture.Models.Count;

        Assert.AreEqual(5, acquired);
        Assert.AreEqual(0, released);
    }
}
