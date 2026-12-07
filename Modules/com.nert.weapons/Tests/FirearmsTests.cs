using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class FirearmsTests
{
    [Test]
    public void Spawn_InsertsFullMagazine()
    {
        var fixture = new WeaponFixture();

        var pistol = fixture.SpawnPistol();
        var ammo = fixture.Reader.ReadAmmo(pistol);
        var inserted = fixture.Reader.ReadInserted(pistol);

        Assert.AreEqual(new AmmoSnapshot(7, 7, false), ammo);
        Assert.AreEqual(fixture.Loaded, inserted);
    }

    [Test]
    public void Fire_SpendsRoundOnNextStep()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();

        fixture.Commands.Fire(pistol);
        var pending = fixture.Reader.ReadAmmo(pistol);
        fixture.Step();
        var fired = fixture.Reader.ReadAmmo(pistol);
        var magazine = fixture.Reader.ReadMagazine(fixture.Loaded);

        Assert.AreEqual(7, pending.Rounds);
        Assert.AreEqual(6, fired.Rounds);
        Assert.AreEqual(new MagazineSnapshot(6, 7), magazine);
    }

    [Test]
    public void Fire_EmptyMagazine_DryFires()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(1);
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Events.Dispatch(new NullReceiver());

        fixture.Commands.Fire(pistol);
        fixture.Step();
        var receiver = new CountingReceiver<DryFiredEvent>();
        fixture.Events.Dispatch(receiver);
        var ammo = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(1, receiver.Count);
        Assert.AreEqual(0, ammo.Rounds);
    }

    [Test]
    public void Fire_WithoutMagazine_DryFires()
    {
        var fixture = new WeaponFixture();
        var inventory = fixture.Spawner.SpawnInventory(1);
        var pistol = fixture.Spawner.SpawnFirearm(TestContent.Pistol, inventory);

        fixture.Commands.Fire(pistol);
        fixture.Step();
        var receiver = new CountingReceiver<DryFiredEvent>();
        fixture.Events.Dispatch(receiver);
        var ammo = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(1, receiver.Count);
        Assert.AreEqual(new AmmoSnapshot(0, 0, false), ammo);
    }

    [Test]
    public void Fire_WhileReloading_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step();

        fixture.Commands.Fire(pistol);
        fixture.Step();
        var ammo = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(new AmmoSnapshot(6, 7, true), ammo);
    }

    [Test]
    public void StartReload_NoFullerSpare_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        fixture.AddSpare(5);
        fixture.Commands.Fire(pistol);
        fixture.Step();

        fixture.Commands.StartReload(pistol);
        fixture.Step();
        var receiver = new CountingReceiver<ReloadStartedEvent>();
        fixture.Events.Dispatch(receiver);
        var ammo = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(0, receiver.Count);
        Assert.IsFalse(ammo.Reloading);
    }

    [Test]
    public void StartReload_FullMagazine_IsRejected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();

        fixture.Commands.StartReload(pistol);
        fixture.Step();
        var receiver = new CountingReceiver<ReloadStartedEvent>();
        fixture.Events.Dispatch(receiver);
        var ammo = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(0, receiver.Count);
        Assert.IsFalse(ammo.Reloading);
    }

    [Test]
    public void Reload_FinishesExactlyAfterReloadTicks()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step();

        fixture.Step(WeaponFixture.ReloadTicks - 1);
        var almost = fixture.Reader.ReadAmmo(pistol);
        fixture.Step();
        var finished = fixture.Reader.ReadAmmo(pistol);

        Assert.AreEqual(new AmmoSnapshot(6, 7, true), almost);
        Assert.AreEqual(new AmmoSnapshot(7, 7, false), finished);
    }

    [Test]
    public void Reload_InsertsFullestSpareAndStoresEjected()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var partial = fixture.AddSpare(3);
        var full = fixture.AddSpare(7);
        for (var i = 0; i < 5; i++)
        {
            fixture.Commands.Fire(pistol);
        }

        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step(WeaponFixture.ReloadTicks + 1);
        var inserted = fixture.Reader.ReadInserted(pistol);
        var slot0 = fixture.Reader.ReadSlot(fixture.Inventory, 0);
        var slot1 = fixture.Reader.ReadSlot(fixture.Inventory, 1);
        var ejected = fixture.Reader.ReadMagazine(fixture.Loaded);

        Assert.AreEqual(full, inserted);
        Assert.AreEqual(partial, slot0);
        Assert.AreEqual(fixture.Loaded, slot1);
        Assert.AreEqual(new MagazineSnapshot(2, 7), ejected);
    }

    [Test]
    public void Despawn_RemovesWeaponAndFreesMagazine()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        fixture.Commands.Fire(pistol);
        fixture.Step();
        fixture.Commands.StartReload(pistol);
        fixture.Step();

        fixture.Commands.Despawn(pistol);
        fixture.Step();
        var alive = fixture.World.Subjects.IsAlive(pistol);
        var magazines = fixture.World.Components<Magazine>();
        var inserted = fixture.World.Components<InsertedMagazine>();
        var insertedIn = fixture.World.Components<InsertedIn>();
        var firearms = fixture.World.Components<Firearm>();
        var reloading = fixture.World.Components<Reloading>();
        var stored = fixture.Spawner.Store(fixture.Inventory, fixture.Loaded);

        Assert.IsFalse(alive);
        Assert.AreEqual(2, magazines.Count);
        Assert.AreEqual(0, inserted.Count);
        Assert.AreEqual(0, insertedIn.Count);
        Assert.AreEqual(0, firearms.Count);
        Assert.AreEqual(0, reloading.Count);
        Assert.IsTrue(stored.IsAccepted);
    }

    [Test]
    public void SameInput_ProducesSameEvents()
    {
        var firstRun = Play();
        var secondRun = Play();

        var expected = new[]
        {
            "@7 shot 1", "@8 shot 0", "@9 click", "@10 reload started",
            "@11 taken from 0", "@11 ejected 0", "@11 stored in 0", "@11 inserted 2", "@11 reload finished"
        };
        Assert.AreEqual(firstRun, secondRun);
        Assert.AreEqual(expected, firstRun);
    }

    private static string[] Play()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(2);
        fixture.Events.Dispatch(new NullReceiver());
        var log = new WeaponEventLog();

        for (var tick = 0; tick < 8; tick++)
        {
            if (tick < 3) fixture.Commands.Fire(pistol);
            if (tick == 3) fixture.Commands.StartReload(pistol);

            fixture.Step();
            fixture.Events.Dispatch(log);
        }

        return log.Entries.ToArray();
    }
}
