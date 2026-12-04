using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Presentation.Tests;

public sealed class ModelRegistryTests
{
    private static readonly SubjectId Pistol = new(1, 1);
    private static readonly SubjectId Revolver = new(2, 1);

    [Test]
    public void Acquire_DifferentAspectsOfSubject_SharesModel()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();

        using var hudHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var inventoryHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<IShotCounterAspect>(Pistol);

        Assert.AreSame(hudHandle.Model, inventoryHandle.Model);
        Assert.AreSame(hudHandle.Model, counterHandle.Model);
        Assert.AreEqual(1, registry.Count);
    }

    [Test]
    public void Dispose_LastHandle_RemovesModel()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var hudHandle = registry.Acquire<IAmmoAspect>(Pistol);
        var inventoryHandle = registry.Acquire<IAmmoAspect>(Pistol);

        hudHandle.Dispose();
        hudHandle.Dispose();
        Assert.AreEqual(1, registry.Count);

        inventoryHandle.Dispose();
        Assert.AreEqual(0, registry.Count);

        weapons.Fire(Pistol);
        using var reopenedHandle = registry.Acquire<IAmmoAspect>(Pistol);
        Assert.AreNotSame(hudHandle.Model, reopenedHandle.Model);
        Assert.AreEqual(6, reopenedHandle.Model.Ammo.Rounds);
    }

    [Test]
    public void Update_IgnoresSubjectsWithoutModels()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        weapons.Add(Revolver, 6);
        var registry = weapons.CreateRegistry();

        using var pistolHandle = registry.Acquire<IAmmoAspect>(Pistol);
        weapons.Fire(Revolver);
        registry.Update();

        Assert.AreEqual(7, pistolHandle.Model.Ammo.Rounds);
        Assert.AreEqual(0, weapons.Queue.CommittedCount);
    }

    [Test]
    public void Acquire_BetweenCommitAndUpdate_DoesNotApplyEventsTwice()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var shots = 0;

        weapons.Fire(Pistol);
        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<IShotCounterAspect>(Pistol);
        using var effects = ammoHandle.Model.On<ShotFiredEvent>(_ => shots++);
        registry.Update();

        Assert.AreEqual(6, ammoHandle.Model.Ammo.Rounds);
        Assert.AreEqual(0, counterHandle.Model.Shots);
        Assert.AreEqual(0, shots);

        weapons.Fire(Pistol);
        registry.Update();

        Assert.AreEqual(5, ammoHandle.Model.Ammo.Rounds);
        Assert.AreEqual(1, counterHandle.Model.Shots);
        Assert.AreEqual(1, shots);
    }

    [Test]
    public void Acquire_SubjectWithoutFactory_Throws()
    {
        var weapons = new FakeWeapons();
        var registry = weapons.CreateRegistry();

        Assert.Throws<InvalidOperationException>(() => registry.Acquire<IAmmoAspect>(Pistol));
        Assert.AreEqual(0, registry.Count);
    }

    [Test]
    public void Acquire_MissingAspect_ThrowsAndKeepsModelsOfOtherHandles()
    {
        var links = new FakeLinks();
        links.Set(Pistol, 1);
        links.Link(Revolver, Pistol);
        var registry = links.CreateRegistry();

        Assert.Throws<InvalidOperationException>(() => registry.Acquire<IAmmoAspect>(Revolver));
        var afterNew = registry.Count;
        using var valueHandle = registry.Acquire<IValueAspect>(Pistol);
        Assert.Throws<InvalidOperationException>(() => registry.Acquire<IAmmoAspect>(Pistol));
        var afterShared = registry.Count;

        Assert.AreEqual(0, afterNew);
        Assert.AreEqual(1, afterShared);
    }

    [Test]
    public void Update_AfterWarmUp_DoesNotAllocate()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        weapons.Add(Revolver, 6);
        var registry = weapons.CreateRegistry();
        var notifications = 0;
        var shots = 0;

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<IShotCounterAspect>(Pistol);
        using var hud = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, _ => notifications++);
        using var icon = ammoHandle.Model.Observe(pistol => pistol.Ammo.Reloading, _ => notifications++);
        using var total = counterHandle.Model.Observe(pistol => pistol.Shots, _ => notifications++);
        using var effects = ammoHandle.Model.On<ShotFiredEvent>(_ => shots++);
        RunFrames(weapons, registry, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(weapons, registry, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
        Assert.AreEqual(1008 * 2, shots);
    }

    private static void RunFrames(FakeWeapons weapons, ModelRegistry registry, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            weapons.Fire(Pistol);
            weapons.Fire(Revolver);
            registry.Update();

            weapons.StartReload(Pistol);
            registry.Update();

            registry.Update();

            weapons.Fire(Pistol);
            weapons.FinishReload(Pistol, 7);
            registry.Update();
        }
    }
}
