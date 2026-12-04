using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Presentation.Tests;

public sealed class ModelRegistryTests
{
    private static readonly SubjectId Pistol = new(1, 1);
    private static readonly SubjectId Revolver = new(2, 1);

    [Test]
    public void Acquire_SameSubjectAndType_SharesModel()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();

        using var hudHandle = registry.Acquire<AmmoAspect>(Pistol);
        using var inventoryHandle = registry.Acquire<AmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<ShotCounterAspect>(Pistol);

        Assert.AreSame(hudHandle.Model, inventoryHandle.Model);
        Assert.AreEqual(2, registry.Count);
    }

    [Test]
    public void Dispose_LastHandle_RemovesModel()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var hudHandle = registry.Acquire<AmmoAspect>(Pistol);
        var inventoryHandle = registry.Acquire<AmmoAspect>(Pistol);

        hudHandle.Dispose();
        hudHandle.Dispose();
        Assert.AreEqual(1, registry.Count);

        inventoryHandle.Dispose();
        Assert.AreEqual(0, registry.Count);

        weapons.Fire(Pistol);
        using var reopenedHandle = registry.Acquire<AmmoAspect>(Pistol);
        Assert.AreNotSame(hudHandle.Model, reopenedHandle.Model);
        Assert.AreEqual(6, reopenedHandle.Model.Current.Rounds);
    }

    [Test]
    public void Update_IgnoresSubjectsWithoutModels()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        weapons.Add(Revolver, 6);
        var registry = weapons.CreateRegistry();

        using var pistolHandle = registry.Acquire<AmmoAspect>(Pistol);
        weapons.Fire(Revolver);
        registry.Update();

        Assert.AreEqual(7, pistolHandle.Model.Current.Rounds);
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
        using var ammoHandle = registry.Acquire<AmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<ShotCounterAspect>(Pistol);
        using var effects = ammoHandle.Model.On<ShotFiredEvent>(_ => shots++);
        registry.Update();

        Assert.AreEqual(6, ammoHandle.Model.Current.Rounds);
        Assert.AreEqual(0, counterHandle.Model.Current);
        Assert.AreEqual(0, shots);

        weapons.Fire(Pistol);
        registry.Update();

        Assert.AreEqual(5, ammoHandle.Model.Current.Rounds);
        Assert.AreEqual(1, counterHandle.Model.Current);
        Assert.AreEqual(1, shots);
    }

    [Test]
    public void Acquire_UnregisteredModel_Throws()
    {
        var registry = new ModelRegistry(new EventQueue());

        Assert.Throws<InvalidOperationException>(() => registry.Acquire<AmmoAspect>(Pistol));
        Assert.AreEqual(0, registry.Count);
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

        using var ammoHandle = registry.Acquire<AmmoAspect>(Pistol);
        using var counterHandle = registry.Acquire<ShotCounterAspect>(Pistol);
        using var hud = ammoHandle.Model.Observe(s => s.Rounds, _ => notifications++);
        using var icon = ammoHandle.Model.Observe(s => s.Reloading, _ => notifications++);
        using var total = counterHandle.Model.Observe(s => s, _ => notifications++);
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
