using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class InputTests
{
    private const int DamageCodecId = 1;

    [Test]
    public void Log_RoundTripsThroughBytes()
    {
        var session = Record(Script);

        var bytes = session.Log.ToBytes();
        var restored = InputLog.FromBytes(bytes);

        Assert.AreEqual(4, restored.Count);
        Assert.AreEqual(4L, restored.LastTick);
        Assert.AreEqual(bytes, restored.ToBytes());
    }

    [Test]
    public void Replay_ReproducesEventsAndState()
    {
        var session = Record(Script);

        var replay = Replay(session.Log, session.Ticks);

        Assert.AreEqual(session.Events, replay.Events);
        Assert.AreEqual(session.State, replay.State);
        Assert.AreEqual(4, session.Log.Count);
    }

    [Test]
    public void DifferentInput_ChangesDigests()
    {
        var session = Record(Script);
        var other = Record((world, first, second, tick) =>
        {
            if (tick == 2) world.Schedule(new DamageOperation(second, 5));
        });

        Assert.AreNotEqual(session.Events, other.Events);
        Assert.AreNotEqual(session.State, other.State);
    }

    [Test]
    public void Schedule_DuringStep_IsNotRecorded()
    {
        var world = new World(new EventQueue());
        var subject = OperationTests.Spawn(world, 100);
        world.Systems.Add(new EchoSystem { Target = subject });
        var recorder = new InputRecorder(CreateCodecs());
        world.ScheduleListener = recorder;

        world.Schedule(new DamageOperation(subject, 1));
        for (var i = 0; i < 6; i++)
        {
            world.Step();
        }

        Assert.AreEqual(1, recorder.Count);
    }

    [Test]
    public void Record_WithoutCodec_Throws()
    {
        var world = new World(new EventQueue());
        var subject = OperationTests.Spawn(world, 10);
        world.ScheduleListener = new InputRecorder(new InputCodecs());

        Assert.Throws<InvalidOperationException>(() => world.Schedule(new DamageOperation(subject, 1)));
        world.Step();
        var health = world.Components<Health>().Read(subject);

        Assert.AreEqual(10, health.Value);
    }

    [Test]
    public void Replay_UnknownCodec_Throws()
    {
        var session = Record(Script);
        var world = new World(new EventQueue());
        var player = new InputPlayer(session.Log, new InputCodecs());

        Assert.Throws<InvalidOperationException>(() => player.Step(world));
    }

    [Test]
    public void FromBytes_RejectsForeignData()
    {
        var bytes = new byte[] { 1, 2, 3, 4, 5 };

        Assert.Throws<InvalidOperationException>(() => InputLog.FromBytes(bytes));
    }

    [Test]
    public void FromBytes_NumberOutOfIntRange_ThrowsInvalidOperation()
    {
        var header = new InputRecorder(CreateCodecs()).ToLog().ToBytes();
        var entry = new InputWriter(16);
        entry.WriteLong(1);
        entry.WriteLong(1L << 40);
        entry.WriteInt(0);
        var tail = entry.ToArray();
        var bytes = new byte[header.Length + tail.Length];
        header.CopyTo(bytes, 0);
        tail.CopyTo(bytes, header.Length);

        Assert.Throws<InvalidOperationException>(() => InputLog.FromBytes(bytes));
    }

    [Test]
    public void RecordAndReplay_AfterWarmUp_DoNotAllocate()
    {
        var codecs = CreateCodecs();
        var source = new World(new EventQueue());
        var target = OperationTests.Spawn(source, 1_000_000);
        var recorder = new InputRecorder(codecs, 64 * 1024);
        source.ScheduleListener = recorder;
        var receiver = new CountingReceiver();
        Drive(source, target, receiver, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Drive(source, target, receiver, 1000);
        var recording = GC.GetAllocatedBytesForCurrentThread() - before;

        var log = recorder.ToLog();
        var replayWorld = new World(new EventQueue());
        OperationTests.Spawn(replayWorld, 1_000_000);
        var player = new InputPlayer(log, codecs);
        Play(replayWorld, player, receiver, 8);
        before = GC.GetAllocatedBytesForCurrentThread();
        Play(replayWorld, player, receiver, 1000);
        var replaying = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, recording);
        Assert.AreEqual(0L, replaying);
        Assert.IsTrue(player.Finished);
    }

    private static void Script(World world, SubjectId first, SubjectId second, int tick)
    {
        if (tick == 0) world.Schedule(new DamageOperation(first, 3));
        if (tick == 1) world.Schedule(new DamageOperation(second, 4));
        if (tick == 1) world.Schedule(new DamageOperation(first, 1));
        if (tick == 3) world.Schedule(new DamageOperation(second, 2));
    }

    private static Session Record(Action<World, SubjectId, SubjectId, int> script)
    {
        var world = CreateWorld(out var first, out var second);
        var recorder = new InputRecorder(CreateCodecs());
        world.ScheduleListener = recorder;
        var digest = new EventDigest();

        for (var tick = 0; tick < 6; tick++)
        {
            script(world, first, second, tick);
            world.Step();
            world.Events.Dispatch(digest);
        }

        var log = recorder.ToLog();
        var state = world.Digest();
        return new Session(log, world.Time.Tick, digest.Value, state);
    }

    private static Session Replay(InputLog log, long ticks)
    {
        var world = CreateWorld(out _, out _);
        var player = new InputPlayer(log, CreateCodecs());
        var digest = new EventDigest();

        while (world.Time.Tick < ticks)
        {
            player.Step(world);
            world.Events.Dispatch(digest);
        }

        var state = world.Digest();
        return new Session(log, world.Time.Tick, digest.Value, state);
    }

    private static World CreateWorld(out SubjectId first, out SubjectId second)
    {
        var world = new World(new EventQueue());
        world.Systems.Add(new RegenerationSystem());
        first = OperationTests.Spawn(world, 10);
        second = OperationTests.Spawn(world, 20);
        return world;
    }

    private static InputCodecs CreateCodecs()
    {
        var codecs = new InputCodecs();
        codecs.Register(DamageCodecId, new DamageCodec());
        return codecs;
    }

    private static void Drive(World world, SubjectId target, CountingReceiver receiver, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            world.Schedule(new DamageOperation(target, 1));
            world.Step();
            world.Events.Dispatch(receiver);
        }
    }

    private static void Play(World world, InputPlayer player, CountingReceiver receiver, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            player.Step(world);
            world.Events.Dispatch(receiver);
        }
    }

    private readonly record struct Session(InputLog Log, long Ticks, ulong Events, ulong State);
}
