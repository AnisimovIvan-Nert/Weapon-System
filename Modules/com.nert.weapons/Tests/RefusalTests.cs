using System.Collections.Generic;
using Nert.Foundation;
using Nert.Simulation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class RefusalTests
{
    [Test]
    public void StartReload_NoFullerMagazine_ReportsReason()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        fixture.AddSpare(3);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Events.Dispatch(new NullSink());

        fixture.Firearms.StartReload(pistol);
        fixture.Step();
        var refusals = Collect(fixture);

        Assert.AreEqual(new[] { (pistol, WeaponRefusal.NoFullerMagazine) }, refusals);
    }

    [Test]
    public void Actions_WhileReloading_ReportReloading()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        var suppressor = fixture.AddMod(TestContent.Suppressor);
        fixture.Firearms.Fire(pistol);
        fixture.Step();
        fixture.Firearms.StartReload(pistol);
        fixture.Step();
        fixture.Events.Dispatch(new NullSink());

        fixture.Firearms.Fire(pistol);
        fixture.Firearms.StartReload(pistol);
        fixture.Firearms.Attach(pistol, suppressor);
        fixture.Step();
        var refusals = Collect(fixture);

        var expected = new[]
        {
            (pistol, WeaponRefusal.Reloading),
            (pistol, WeaponRefusal.Reloading),
            (pistol, WeaponRefusal.Reloading)
        };
        Assert.AreEqual(expected, refusals);
    }

    [Test]
    public void Detach_FullInventory_ReportsInventoryFull()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol(7, 0);
        var funnel = fixture.AddMod(TestContent.Funnel);
        fixture.Firearms.Attach(pistol, funnel);
        fixture.Step();
        for (var i = 0; i < WeaponFixture.InventoryCapacity; i++)
        {
            fixture.AddSpare(1);
        }

        fixture.Events.Dispatch(new NullSink());

        fixture.Firearms.Detach(pistol, ModSlot.Magwell);
        fixture.Firearms.Detach(pistol, ModSlot.Muzzle);
        fixture.Step();
        var refusals = Collect(fixture);
        var attached = fixture.Firearms.ReadAttached(pistol, ModSlot.Magwell);

        Assert.AreEqual(new[] { (pistol, WeaponRefusal.InventoryFull), (pistol, WeaponRefusal.SlotEmpty) }, refusals);
        Assert.AreEqual(funnel, attached);
    }

    [Test]
    public void Setup_Store_ReturnsReasonWithoutEvent()
    {
        var fixture = new WeaponFixture();
        fixture.SpawnPistol(7, 0);
        var committed = fixture.Events.CommittedCount;

        var verdict = fixture.Firearms.Store(fixture.Inventory, fixture.Loaded);

        Assert.AreEqual(Refusals.Reject(fixture.Inventory, WeaponRefusal.ItemUnavailable), verdict);
        Assert.AreEqual(committed, fixture.Events.CommittedCount);
    }

    [Test]
    public void AmmoAspect_DeliversRefusal()
    {
        var fixture = new WeaponFixture();
        var pistol = fixture.SpawnPistol();
        using var ammoHandle = fixture.Models.Acquire<IAmmoAspect>(pistol);
        var log = new List<WeaponRefusal>();
        using var refusals = ammoHandle.Model.On<OperationRejectedEvent>(rejected =>
        {
            var reason = Refusals.ReasonOf(rejected.Reason);
            log.Add(reason);
        });

        fixture.Firearms.StartReload(pistol);
        fixture.Step();
        fixture.Models.Update();

        Assert.AreEqual(new[] { WeaponRefusal.NoFullerMagazine }, log);
    }

    private static List<(SubjectId, WeaponRefusal)> Collect(WeaponFixture fixture)
    {
        var sink = new RefusalSink();
        fixture.Events.Dispatch(sink);
        return sink.Refusals;
    }
}
