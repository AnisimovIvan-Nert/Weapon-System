using Nert.Foundation;
using Nert.Simulation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class ReplayTests
{
    private const int SessionTicks = 600;

    [Test]
    public void Session_ReplaysToSameEventsAndState()
    {
        var recorded = Record(12345);

        var replayed = Replay(recorded.Log);

        Assert.Greater(recorded.Receiver.Shots, 20);
        Assert.Greater(recorded.Receiver.Reloads, 2);
        Assert.Greater(recorded.Receiver.Swaps, 2);
        Assert.Greater(recorded.Receiver.Refusals, 2);
        Assert.AreEqual(recorded.Receiver.Digest, replayed.Receiver.Digest);
        Assert.AreEqual(recorded.State, replayed.State);
    }

    [Test]
    public void Session_ReplaysFromSavedBytes()
    {
        var recorded = Record(777);
        var bytes = recorded.Log.ToBytes();

        var restored = InputLog.FromBytes(bytes);
        var replayed = Replay(restored);

        Assert.AreEqual(recorded.Log.Count, restored.Count);
        Assert.AreEqual(recorded.State, replayed.State);
    }

    [Test]
    public void DifferentSession_DiffersInEventsAndState()
    {
        var first = Record(1);
        var second = Record(2);

        Assert.AreNotEqual(first.Receiver.Digest, second.Receiver.Digest);
        Assert.AreNotEqual(first.State, second.State);
    }

    [Test]
    public void Session_KeepsReverseLinksConsistent()
    {
        var setup = Setup();
        var receiver = new SessionReceiver();
        var random = 4242u;

        for (var tick = 0; tick < SessionTicks; tick++)
        {
            random = random * 1664525 + 1013904223;
            Act(setup, random >> 24);
            setup.Fixture.Step();
            LinkAssert.Consistent(setup.Fixture.World);
            setup.Fixture.Events.Dispatch(receiver);
        }

        Assert.Greater(receiver.Reloads, 2);
        Assert.Greater(receiver.Swaps, 2);
    }

    private static Session Record(uint seed)
    {
        var setup = Setup();
        var recorder = new InputRecorder(CreateCodecs());
        setup.Fixture.World.ScheduleListener = recorder;
        var receiver = new SessionReceiver();
        setup.Fixture.Events.Dispatch(new NullReceiver());
        var random = seed;

        for (var tick = 0; tick < SessionTicks; tick++)
        {
            random = random * 1664525 + 1013904223;
            Act(setup, random >> 24);
            setup.Fixture.Step();
            setup.Fixture.Events.Dispatch(receiver);
        }

        var log = recorder.ToLog();
        var state = setup.Fixture.World.Digest();
        return new Session(log, receiver, state);
    }

    private static Session Replay(InputLog log)
    {
        var setup = Setup();
        var player = new InputPlayer(log, CreateCodecs());
        var receiver = new SessionReceiver();
        setup.Fixture.Events.Dispatch(new NullReceiver());

        while (setup.Fixture.World.Time.Tick < SessionTicks)
        {
            player.Step(setup.Fixture.World);
            setup.Fixture.Events.Dispatch(receiver);
        }

        var state = setup.Fixture.World.Digest();
        return new Session(log, receiver, state);
    }

    private static void Act(SessionSetup setup, uint roll)
    {
        var commands = setup.Fixture.Commands;
        switch (roll % 16)
        {
            case < 6:
                commands.Fire(setup.Pistol);
                break;
            case 6:
            case 7:
                commands.StartReload(setup.Pistol);
                break;
            case 8:
                commands.Attach(setup.Pistol, setup.Suppressor);
                break;
            case 9:
                commands.Attach(setup.Pistol, setup.Compensator);
                break;
            case 10:
                commands.Attach(setup.Pistol, setup.Funnel);
                break;
            case 11:
                commands.Detach(setup.Pistol, ModSlot.Muzzle);
                break;
            case 12:
                commands.Detach(setup.Pistol, ModSlot.Magwell);
                break;
        }
    }

    private static SessionSetup Setup()
    {
        var fixture = new WeaponFixture();
        var magazine = TestContent.Magazine(7);
        var catalog = new WeaponCatalog();
        catalog.Add("Pistol", in TestContent.Pistol);
        catalog.Add("Magazine", in magazine);
        catalog.Add("Suppressor", in TestContent.Suppressor);
        catalog.Add("Compensator", in TestContent.Compensator);
        catalog.Add("Funnel", in TestContent.Funnel);
        var loadout = new LoadoutDefinition(
            WeaponFixture.InventoryCapacity,
            TestContent.Pistol.Id,
            magazine.Id,
            7,
            [
                new LoadoutItem(magazine.Id, 7),
                new LoadoutItem(magazine.Id, 7),
                new LoadoutItem(TestContent.Suppressor.Id, 0),
                new LoadoutItem(TestContent.Compensator.Id, 0)
            ],
            [TestContent.Funnel.Id]);
        var spawned = fixture.Spawner.SpawnLoadout(catalog, loadout);
        return new SessionSetup(fixture, spawned.Firearm, spawned.Stored[2], spawned.Stored[3], spawned.Attached[0]);
    }

    private static InputCodecs CreateCodecs()
    {
        var codecs = new InputCodecs();
        WeaponInputCodecs.Register(codecs);
        return codecs;
    }

    private sealed record SessionSetup(WeaponFixture Fixture, SubjectId Pistol, SubjectId Suppressor, SubjectId Compensator, SubjectId Funnel);

    private sealed record Session(InputLog Log, SessionReceiver Receiver, ulong State);
}
