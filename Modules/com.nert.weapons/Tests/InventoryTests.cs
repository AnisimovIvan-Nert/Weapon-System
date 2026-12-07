using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class InventoryTests
{
    private static readonly MagazineDefinition Magazine = TestContent.Magazine(7);

    [Test]
    public void SpawnInventory_AboveMaxCapacity_IsRefused()
    {
        var fixture = new WeaponFixture();

        var refused = fixture.Spawner.SpawnInventory(Inventory.MaxCapacity + 1);
        var largest = fixture.Spawner.SpawnInventory(Inventory.MaxCapacity);
        var capacity = fixture.Reader.ReadCapacity(largest);

        Assert.AreEqual(default(SubjectId), refused);
        Assert.AreEqual(Inventory.MaxCapacity, capacity);
    }

    [Test]
    public void Store_AtMaxCapacity_FillsEverySlotThenRefuses()
    {
        var fixture = new WeaponFixture();
        var inventory = fixture.Spawner.SpawnInventory(Inventory.MaxCapacity);
        var magazines = new SubjectId[Inventory.MaxCapacity + 1];
        for (var i = 0; i < magazines.Length; i++)
        {
            magazines[i] = fixture.Spawner.SpawnMagazine(in Magazine, 7);
        }

        var accepted = 0;
        for (var i = 0; i < Inventory.MaxCapacity; i++)
        {
            var verdict = fixture.Spawner.Store(inventory, magazines[i]);
            if (verdict.IsAccepted) accepted++;
        }

        var overflow = fixture.Spawner.Store(inventory, magazines[Inventory.MaxCapacity]);
        var last = fixture.Reader.ReadSlot(inventory, Inventory.MaxCapacity - 1);

        Assert.AreEqual(Inventory.MaxCapacity, accepted);
        Assert.IsFalse(overflow.IsAccepted);
        Assert.AreEqual(magazines[Inventory.MaxCapacity - 1], last);
    }

    [Test]
    public void Store_AfterTake_ReusesFreedSlot()
    {
        var fixture = new WeaponFixture();
        var inventory = fixture.Spawner.SpawnInventory(3);
        for (var i = 0; i < 3; i++)
        {
            var magazine = fixture.Spawner.SpawnMagazine(in Magazine, 7);
            fixture.Spawner.Store(inventory, magazine);
        }

        var middle = fixture.Reader.ReadSlot(inventory, 1);
        var take = new TakeItemOperation(middle);
        fixture.World.Execute(ref take);
        var replacement = fixture.Spawner.SpawnMagazine(in Magazine, 3);
        var stored = fixture.Spawner.Store(inventory, replacement);
        var occupant = fixture.Reader.ReadSlot(inventory, 1);

        Assert.IsTrue(stored.IsAccepted);
        Assert.AreEqual(replacement, occupant);
    }
}
