using System;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class LoadoutTests
{
    private static readonly MagazineDefinition Standard = new(ContentId.Of("test.loadout.standard"), 7);
    private static readonly MagazineDefinition Extended = new(ContentId.Of("test.loadout.extended"), 12);

    [Test]
    public void SpawnLoadout_InsertsStoresAndAttaches()
    {
        var fixture = new WeaponFixture();
        var catalog = CreateCatalog();
        var loadout = new LoadoutDefinition(
            4,
            TestContent.Pistol.Id,
            Standard.Id,
            5,
            [new LoadoutItem(Extended.Id, 9), new LoadoutItem(TestContent.Suppressor.Id, 0)],
            [TestContent.Funnel.Id]);

        var spawned = fixture.Spawner.SpawnLoadout(catalog, loadout);
        var ammo = fixture.Reader.ReadAmmo(spawned.Firearm);
        var spare = fixture.Reader.ReadSlot(spawned.Inventory, 0);
        var spareMagazine = fixture.Reader.ReadMagazine(spare);
        var stored = fixture.Reader.ReadSlot(spawned.Inventory, 1);
        var storedMod = fixture.Reader.ReadMod(stored);
        var funnel = fixture.Reader.ReadAttached(spawned.Firearm, ModSlot.Magwell);
        var stats = fixture.Reader.ReadStats(spawned.Firearm);
        var capacity = fixture.Reader.ReadCapacity(spawned.Inventory);

        Assert.AreEqual(new AmmoSnapshot(5, 7, false), ammo);
        Assert.AreEqual(new MagazineSnapshot(9, 12), spareMagazine);
        Assert.AreEqual(new ModSnapshot(TestContent.Suppressor.Id, ModSlot.Muzzle), storedMod);
        Assert.AreEqual(spawned.Attached[0], funnel);
        Assert.AreEqual(new StatsSnapshot(2, false), stats);
        Assert.AreEqual(4, capacity);
    }

    [Test]
    public void SpawnLoadout_TwoModsInOneSlot_ThrowsBeforeSpawning()
    {
        var fixture = new WeaponFixture();
        var catalog = CreateCatalog();
        var loadout = new LoadoutDefinition(
            2, TestContent.Pistol.Id, default, 0, [], [TestContent.Suppressor.Id, TestContent.Compensator.Id]);

        var error = Assert.Throws<InvalidOperationException>(() => fixture.Spawner.SpawnLoadout(catalog, loadout));

        StringAssert.Contains("Muzzle", error.Message);
        Assert.AreEqual(0, fixture.World.Subjects.Count);
    }

    [Test]
    public void SpawnLoadout_TooManyInventorySlots_ThrowsBeforeSpawning()
    {
        var fixture = new WeaponFixture();
        var catalog = CreateCatalog();
        var loadout = new LoadoutDefinition(Inventory.MaxCapacity + 1, TestContent.Pistol.Id, default, 0, [], []);

        var error = Assert.Throws<InvalidOperationException>(() => fixture.Spawner.SpawnLoadout(catalog, loadout));

        StringAssert.Contains($"not {Inventory.MaxCapacity + 1}", error.Message);
        Assert.AreEqual(0, fixture.World.Subjects.Count);
    }

    [Test]
    public void SpawnLoadout_RoundsOverCapacity_ThrowsBeforeSpawning()
    {
        var fixture = new WeaponFixture();
        var catalog = CreateCatalog();
        var loadout = new LoadoutDefinition(2, TestContent.Pistol.Id, Standard.Id, 7, [new LoadoutItem(Standard.Id, 8)], []);

        var error = Assert.Throws<InvalidOperationException>(() => fixture.Spawner.SpawnLoadout(catalog, loadout));

        StringAssert.Contains("8 rounds into Standard", error.Message);
        Assert.AreEqual(0, fixture.World.Subjects.Count);
    }

    [Test]
    public void SpawnLoadout_FirearmInInventory_ThrowsBeforeSpawning()
    {
        var fixture = new WeaponFixture();
        var catalog = CreateCatalog();
        var loadout = new LoadoutDefinition(2, TestContent.Pistol.Id, default, 0, [new LoadoutItem(TestContent.Pistol.Id, 0)], []);

        var error = Assert.Throws<InvalidOperationException>(() => fixture.Spawner.SpawnLoadout(catalog, loadout));

        StringAssert.Contains("stores Pistol", error.Message);
        Assert.AreEqual(0, fixture.World.Subjects.Count);
    }

    private static WeaponCatalog CreateCatalog()
    {
        var catalog = new WeaponCatalog();
        catalog.Add("Pistol", in TestContent.Pistol);
        catalog.Add("Standard", in Standard);
        catalog.Add("Extended", in Extended);
        catalog.Add("Suppressor", in TestContent.Suppressor);
        catalog.Add("Compensator", in TestContent.Compensator);
        catalog.Add("Funnel", in TestContent.Funnel);
        return catalog;
    }
}
