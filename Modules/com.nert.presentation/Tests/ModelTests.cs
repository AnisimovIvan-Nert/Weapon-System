using System;
using System.Collections.Generic;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Presentation.Tests;

public sealed class ModelTests
{
    private static readonly SubjectId Pistol = new(1, 1);
    private static readonly SubjectId Revolver = new(2, 1);

    [Test]
    public void Observe_ReportsCurrentSliceImmediately()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var rounds = new List<int>();

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var watch = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, rounds.Add);

        CollectionAssert.AreEqual(new[] { 7 }, rounds);
    }

    [Test]
    public void Observe_ReportsOnlyWhenSliceChanges()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 2);
        var registry = weapons.CreateRegistry();
        var rounds = new List<int>();
        var empty = new List<bool>();
        var reloading = new List<bool>();

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var hud = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, rounds.Add);
        using var badge = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds == 0, empty.Add);
        using var icon = ammoHandle.Model.Observe(pistol => pistol.Ammo.Reloading, reloading.Add);

        weapons.Fire(Pistol);
        registry.Update();
        weapons.Fire(Pistol);
        registry.Update();
        weapons.StartReload(Pistol);
        registry.Update();
        weapons.FinishReload(Pistol, 7);
        registry.Update();

        CollectionAssert.AreEqual(new[] { 2, 1, 0, 7 }, rounds);
        CollectionAssert.AreEqual(new[] { false, true, false }, empty);
        CollectionAssert.AreEqual(new[] { false, true, false }, reloading);
    }

    [Test]
    public void Observe_NotifiesOncePerUpdateWithLatestState()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var rounds = new List<int>();

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var hud = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, rounds.Add);

        weapons.Fire(Pistol);
        weapons.Fire(Pistol);
        weapons.Fire(Pistol);
        registry.Update();

        CollectionAssert.AreEqual(new[] { 7, 4 }, rounds);
    }

    [Test]
    public void On_DeliversEventsAfterAllObserversSawNewState()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var log = new List<string>();

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var shotsHandle = registry.Acquire<IShotCounterAspect>(Pistol);
        using var effects = ammoHandle.Model.On<ShotFiredEvent>(e =>
            log.Add($"shot {e.AmmoLeft} model {ammoHandle.Model.Ammo.Rounds} shots {shotsHandle.Model.Shots}"));
        using var hud = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, r => log.Add($"rounds {r}"));
        using var counter = shotsHandle.Model.Observe(pistol => pistol.Shots, s => log.Add($"shots {s}"));

        weapons.Fire(Pistol);
        registry.Update();

        CollectionAssert.AreEqual(
            new[] { "rounds 7", "shots 0", "rounds 6", "shots 1", "shot 6 model 6 shots 1" },
            log);
    }

    [Test]
    public void On_KeepsEnqueueOrderAcrossTypesAndSubjects()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        weapons.Add(Revolver, 6);
        var registry = weapons.CreateRegistry();
        var log = new List<string>();

        using var pistolHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var revolverHandle = registry.Acquire<IAmmoAspect>(Revolver);
        using var pistolShots = pistolHandle.Model.On<ShotFiredEvent>(_ => log.Add("pistol shot"));
        using var revolverShots = revolverHandle.Model.On<ShotFiredEvent>(_ => log.Add("revolver shot"));
        using var revolverReload = revolverHandle.Model.On<ReloadStartedEvent>(_ => log.Add("revolver reload"));

        weapons.Fire(Revolver);
        weapons.Fire(Pistol);
        weapons.StartReload(Revolver);
        weapons.Fire(Pistol);
        registry.Update();

        CollectionAssert.AreEqual(
            new[] { "revolver shot", "pistol shot", "revolver reload", "pistol shot" },
            log);
    }

    [Test]
    public void Dispose_StopsNotifications()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var rounds = new List<int>();
        var shots = 0;

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        var hud = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, rounds.Add);
        var effects = ammoHandle.Model.On<ShotFiredEvent>(_ => shots++);
        hud.Dispose();
        effects.Dispose();
        effects.Dispose();

        weapons.Fire(Pistol);
        registry.Update();

        CollectionAssert.AreEqual(new[] { 7 }, rounds);
        Assert.AreEqual(0, shots);
    }

    [Test]
    public void Dispose_InsideCallback_SkipsDisposedSubscribers()
    {
        var weapons = new FakeWeapons();
        weapons.Add(Pistol, 7);
        var registry = weapons.CreateRegistry();
        var late = new List<int>();
        var lateShots = 0;
        IDisposable lateWatch = null;
        IDisposable lateEffects = null;

        using var ammoHandle = registry.Acquire<IAmmoAspect>(Pistol);
        using var closer = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, _ => lateWatch?.Dispose());
        using var effectsCloser = ammoHandle.Model.On<ShotFiredEvent>(_ => lateEffects?.Dispose());
        lateWatch = ammoHandle.Model.Observe(pistol => pistol.Ammo.Rounds, late.Add);
        lateEffects = ammoHandle.Model.On<ShotFiredEvent>(_ => lateShots++);

        weapons.Fire(Pistol);
        registry.Update();

        CollectionAssert.AreEqual(new[] { 7 }, late);
        Assert.AreEqual(0, lateShots);
    }
}
