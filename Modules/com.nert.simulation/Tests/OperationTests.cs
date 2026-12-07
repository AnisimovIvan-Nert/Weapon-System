using System;
using System.Collections.Generic;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class OperationTests
{
    [Test]
    public void Execute_Success_CommitsChangesAndEvents()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var subject = Spawn(world, 10);

        var damage = new DamageOperation(subject, 3);
        var verdict = world.Execute(ref damage);
        var health = world.Components<Health>().Read(subject);

        Assert.IsTrue(verdict.IsAccepted);
        Assert.AreEqual(7, health.Value);
        Assert.AreEqual(0, queue.StagedCount);
        Assert.AreEqual(2, queue.CommittedCount);
    }

    [Test]
    public void Execute_ValidationFails_ChangesNothing()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var revision = queue.Revision;

        var missing = new SubjectId(5, 1);
        var damage = new DamageOperation(missing, 3);
        var verdict = world.Execute(ref damage);

        Assert.AreEqual(Verdict.Reject(missing, TestReasons.NoHealth), verdict);
        Assert.AreEqual(revision, queue.Revision);
        Assert.AreEqual(0, queue.CommittedCount);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Execute_Failure_RestoresExactState(bool throws)
    {
        var outcome = throws ? Outcome.Throw : Outcome.Fail;
        var queue = new EventQueue();
        var world = new World(queue);
        var first = Spawn(world, 1);
        Spawn(world, 2);
        var third = Spawn(world, 3);
        var fourth = Spawn(world, 4);
        var before = Snapshot(world);
        var revision = queue.Revision;
        var committed = queue.CommittedCount;

        var reshape = new ReshapeOperation(fourth, first, third, outcome);
        if (outcome == Outcome.Throw)
        {
            Assert.Throws<InvalidOperationException>(() => world.Execute(ref reshape));
        }
        else
        {
            var verdict = world.Execute(ref reshape);
            Assert.AreEqual(Verdict.ExecutionFailed, verdict);
        }

        var after = Snapshot(world);
        var thirdAlive = world.Subjects.IsAlive(third);
        Assert.AreEqual(before, after);
        Assert.IsTrue(thirdAlive);
        Assert.AreEqual(revision, queue.Revision);
        Assert.AreEqual(committed, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);

        var reused = Spawn(world, 5);
        Assert.AreEqual(new SubjectId(4, 1), reused);
    }

    [Test]
    public void Execute_Nested_CommitsOnceWithOuterOperation()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var subject = Spawn(world, 10);
        var revision = queue.Revision;

        var doubleDamage = new DoubleDamageOperation(subject, 2, Outcome.Succeed);
        world.Execute(ref doubleDamage);
        var health = world.Components<Health>().Read(subject);

        Assert.AreEqual(6, health.Value);
        Assert.AreEqual(revision.Next(), queue.Revision);
    }

    [Test]
    public void Execute_NestedFailure_RollsBackWholeOperation()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var subject = Spawn(world, 10);
        var committed = queue.CommittedCount;

        var doubleDamage = new DoubleDamageOperation(subject, 2, Outcome.Fail);
        Assert.Throws<InvalidOperationException>(() => world.Execute(ref doubleDamage));
        var health = world.Components<Health>().Read(subject);

        Assert.AreEqual(10, health.Value);
        Assert.AreEqual(committed, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);
    }

    [Test]
    public void Execute_WithRollback_AfterWarmUp_DoesNotAllocate()
    {
        var world = new World(new EventQueue());
        var subject = Spawn(world, 1000);
        var receiver = new CountingReceiver();
        Cycle(world, subject, receiver, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Cycle(world, subject, receiver, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
    }

    internal static SubjectId Spawn(World world, int health)
    {
        var spawn = new SpawnOperation(health);
        world.Execute(ref spawn);
        return spawn.Subject;
    }

    private static string Snapshot(World world)
    {
        var healths = world.Components<Health>();
        var parts = new List<string> { $"count {world.Subjects.Count}" };
        for (var i = 0; i < healths.Count; i++)
        {
            var subject = healths.SubjectAt(i);
            var value = healths.ValueAt(i).Value;
            parts.Add($"{subject}={value}");
        }

        return string.Join(", ", parts);
    }

    private static void Cycle(World world, SubjectId subject, CountingReceiver receiver, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var damage = new DamageOperation(subject, 1);
            world.Execute(ref damage);
            var failed = new DamageOperation(subject, 1, Outcome.Fail);
            world.Execute(ref failed);
            world.Events.Dispatch(receiver);
        }
    }
}
