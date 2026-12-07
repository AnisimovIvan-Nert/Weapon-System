using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class StepTests
{
    [Test]
    public void Schedule_RunsOnNextStepInOrder()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var first = OperationTests.Spawn(world, 10);
        var second = OperationTests.Spawn(world, 20);
        queue.Dispatch(new CountingSink());

        world.Schedule(new DamageOperation(second, 5));
        world.Schedule(new DamageOperation(first, 1));
        var pending = world.Components<Health>().Read(second);
        world.Step();
        var sink = new RecordingSink();
        queue.Dispatch(sink);

        Assert.AreEqual(20, pending.Value);
        Assert.AreEqual(new[] { "health 1 15 @3", "health 0 9 @4" }, sink.Log);
    }

    [Test]
    public void Schedule_FromScheduledOperation_RunsOnFollowingStep()
    {
        var world = new World(new EventQueue());
        var subject = OperationTests.Spawn(world, 10);

        world.Schedule(new DeferDamageOperation(subject, 3));
        world.Step();
        var afterFirst = world.Components<Health>().Read(subject).Value;
        world.Step();
        var afterSecond = world.Components<Health>().Read(subject).Value;

        Assert.AreEqual(10, afterFirst);
        Assert.AreEqual(7, afterSecond);
    }

    [Test]
    public void Step_CommitsEventsSystemsEnqueueOutsideOperations()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var subject = OperationTests.Spawn(world, 10);
        world.Systems.Add(new AnnouncingSystem { Target = subject });
        queue.Dispatch(new CountingSink());

        world.Step();
        var sink = new CountingSink();
        queue.Dispatch(sink);

        Assert.AreEqual(0, queue.StagedCount);
        Assert.AreEqual(1, sink.Count);
    }

    [Test]
    public void Step_RunsSystemsAfterScheduledOperations()
    {
        var world = new World(new EventQueue());
        var subject = OperationTests.Spawn(world, 10);
        var recorder = new TickRecorder { Watched = subject };
        world.Systems.Add(new RegenerationSystem());
        world.Systems.Add(recorder);

        world.Schedule(new DamageOperation(subject, 5));
        world.Step();
        world.Step();

        Assert.AreEqual(2L, world.Time.Tick);
        Assert.AreEqual(new[] { "tick 1 health 6", "tick 2 health 7" }, recorder.Log);
    }

    [Test]
    public void Step_FailedScheduledOperation_RollsBackAndClearsSchedule()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var subject = OperationTests.Spawn(world, 10);
        var committed = queue.CommittedCount;

        world.Schedule(new DamageOperation(subject, 5, Outcome.Throw));
        Assert.Throws<InvalidOperationException>(() => world.Step());
        world.Step();
        var health = world.Components<Health>().Read(subject);

        Assert.AreEqual(10, health.Value);
        Assert.AreEqual(committed, queue.CommittedCount);
    }

    [Test]
    public void SameSchedule_ProducesSameEvents()
    {
        var firstRun = Run();
        var secondRun = Run();

        Assert.AreEqual(firstRun, secondRun);
    }

    [Test]
    public void Step_AfterWarmUp_DoesNotAllocate()
    {
        var world = new World(new EventQueue());
        var subject = OperationTests.Spawn(world, 10);
        world.Systems.Add(new RegenerationSystem());
        var sink = new CountingSink();
        Steps(world, subject, sink, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Steps(world, subject, sink, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
    }

    private static string[] Run()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        world.Systems.Add(new RegenerationSystem());
        var first = OperationTests.Spawn(world, 10);
        var second = OperationTests.Spawn(world, 20);
        var sink = new RecordingSink();

        for (var tick = 0; tick < 5; tick++)
        {
            if (tick % 2 == 0) world.Schedule(new DamageOperation(first, 3));
            else world.Schedule(new DamageOperation(second, 4));

            world.Step();
            queue.Dispatch(sink);
        }

        return sink.Log.ToArray();
    }

    private static void Steps(World world, SubjectId subject, CountingSink sink, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            world.Schedule(new DamageOperation(subject, 1));
            world.Step();
            world.Events.Dispatch(sink);
        }
    }
}
