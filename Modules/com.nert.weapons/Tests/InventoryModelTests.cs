using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class InventoryModelTests
{
    [Test]
    public void Acquire_ReadsSlotsFromSimulation()
    {
        var fixture = new WeaponFixture();
        fixture.SpawnPistol(7, 0);
        fixture.AddSpare(7);
        fixture.AddSpare(3);

        using var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        var inventory = inventoryHandle.Model;
        var first = inventory.TryReadItem(0, out var firstMagazine);
        var second = inventory.TryReadItem(1, out var secondMagazine);
        var third = inventory.TryReadItem(2, out _);

        Assert.AreEqual(new InventorySnapshot(5, 2, 10, 1), inventory.Inventory);
        Assert.IsTrue(first);
        Assert.AreEqual(new AmmoSnapshot(7, 7, false), firstMagazine.Ammo);
        Assert.IsTrue(second);
        Assert.AreEqual(new AmmoSnapshot(3, 7, false), secondMagazine.Ammo);
        Assert.IsFalse(third);
    }

    [Test]
    public void Reload_SwapsSlotsAndSharesMagazineModels()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        fixture.AddSpare(3);
        fixture.AddSpare(7);
        using var ammoHandle = fixture.Models.Acquire<IAmmoAspect>(pistol);
        using var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        for (var i = 0; i < 5; i++)
        {
            fixture.Firearms.Fire(pistol);
        }

        fixture.Step();
        fixture.Models.Update();
        fixture.Firearms.StartReload(pistol);
        fixture.Step(WeaponFixture.ReloadTicks + 1);
        fixture.Models.Update();
        var inventory = inventoryHandle.Model;
        inventory.TryReadItem(1, out var ejected);
        var models = fixture.Models.Count;

        Assert.AreEqual(new AmmoSnapshot(7, 7, false), ammoHandle.Model.Ammo);
        Assert.AreEqual(new InventorySnapshot(5, 2, 5, 2), inventory.Inventory);
        Assert.AreEqual(new AmmoSnapshot(2, 7, false), ejected.Ammo);
        Assert.AreEqual(5, models);
    }

    [Test]
    public void Dispose_ReleasesMagazineModels()
    {
        var fixture = new WeaponFixture();
        fixture.SpawnPistol(7, 2);

        var inventoryHandle = fixture.Models.Acquire<IInventoryAspect>(fixture.Inventory);
        var acquired = fixture.Models.Count;
        inventoryHandle.Dispose();
        var released = fixture.Models.Count;

        Assert.AreEqual(3, acquired);
        Assert.AreEqual(0, released);
    }
}
