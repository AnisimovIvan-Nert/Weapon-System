using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class RuleTests
{
    [Test]
    public void Rule_RejectsBeforeValidate()
    {
        var world = new World(new EventQueue());
        world.Rules.Add(new FrozenRule());
        var subject = world.Subjects.Create();
        Freeze(world, subject);

        var damage = new DamageOperation(subject, 1);
        var verdict = world.Execute(ref damage);

        Assert.AreEqual(Verdict.Reject(subject, TestReasons.Frozen), verdict);
    }

    [Test]
    public void Rules_StopAtFirstRejection()
    {
        var world = new World(new EventQueue());
        var frozenRule = new FrozenRule();
        var counting = new CountingValidation();
        world.Rules.Add(frozenRule);
        world.Rules.Add(counting);
        var subject = OperationTests.Spawn(world, 10);
        Freeze(world, subject);

        var damage = new DamageOperation(subject, 1);
        world.Execute(ref damage);

        Assert.AreEqual(1, frozenRule.Checks);
        Assert.AreEqual(0, counting.Checks);
    }

    [Test]
    public void Execute_Rejected_DoesNotEnqueueEvent()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        world.Rules.Add(new FrozenRule());
        var subject = OperationTests.Spawn(world, 10);
        Freeze(world, subject);
        var committed = queue.CommittedCount;

        var damage = new DamageOperation(subject, 1);
        world.Execute(ref damage);

        Assert.AreEqual(committed, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);
    }

    [Test]
    public void Schedule_Rejected_EnqueuesEventAndKeepsState()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        world.Rules.Add(new FrozenRule());
        var subject = OperationTests.Spawn(world, 10);
        Freeze(world, subject);
        queue.Dispatch(new CountingReceiver());

        world.Schedule(new DamageOperation(subject, 4));
        world.Step();
        var receiver = new RejectionReceiver();
        queue.Dispatch(receiver);
        var health = world.Components<Health>().Read(subject);

        Assert.AreEqual(new[] { new OperationRejectedEvent(subject, TestReasons.Frozen) }, receiver.Rejections);
        Assert.AreEqual(10, health.Value);
    }

    [Test]
    public void Nested_Rejection_RollsBackOuterOperation()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        world.Rules.Add(new FrozenRule());
        var first = OperationTests.Spawn(world, 10);
        var second = OperationTests.Spawn(world, 10);
        Freeze(world, second);
        var revision = queue.Revision;

        var chain = new ChainDamageOperation(first, second, 3);
        var verdict = world.Execute(ref chain);
        var health = world.Components<Health>().Read(first);

        Assert.AreEqual(Verdict.Reject(second, TestReasons.Frozen), verdict);
        Assert.AreEqual(10, health.Value);
        Assert.AreEqual(revision, queue.Revision);
    }

    [Test]
    public void Schedule_RejectedAfterWarmUp_DoesNotAllocate()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        world.Rules.Add(new FrozenRule());
        var subject = OperationTests.Spawn(world, 10);
        Freeze(world, subject);
        var receiver = new CountingReceiver();
        Reject(world, subject, receiver, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Reject(world, subject, receiver, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
        Assert.Greater(receiver.Count, 1000);
    }

    private static void Freeze(World world, SubjectId subject)
    {
        var freeze = new FreezeOperation(subject);
        world.Execute(ref freeze);
    }

    private static void Reject(World world, SubjectId subject, CountingReceiver receiver, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            world.Schedule(new DamageOperation(subject, 1));
            world.Step();
            world.Events.Dispatch(receiver);
        }
    }
}
