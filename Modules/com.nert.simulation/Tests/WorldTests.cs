using System;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class WorldTests
{
    [Test]
    public void Create_ReturnsDistinctAliveSubjects()
    {
        var world = new World(new EventQueue());

        var first = world.Subjects.Create();
        var second = world.Subjects.Create();

        var firstAlive = world.Subjects.IsAlive(first);
        var secondAlive = world.Subjects.IsAlive(second);
        var defaultAlive = world.Subjects.IsAlive(default);

        Assert.AreNotEqual(first, second);
        Assert.IsTrue(firstAlive);
        Assert.IsTrue(secondAlive);
        Assert.IsFalse(defaultAlive);
        Assert.AreEqual(2, world.Subjects.Count);
    }

    [Test]
    public void CreateAndDestroy_OutsideOperation_CommitEvents()
    {
        var queue = new EventQueue();
        var world = new World(queue);

        var subject = world.Subjects.Create();
        world.Subjects.Destroy(subject);
        var receiver = new CountingReceiver();
        queue.Dispatch(receiver);

        Assert.AreEqual(0, queue.StagedCount);
        Assert.AreEqual(2, receiver.Count);
    }

    [Test]
    public void Destroy_ReusesIndexWithNewGeneration()
    {
        var world = new World(new EventQueue());
        var first = world.Subjects.Create();

        world.Subjects.Destroy(first);
        var reused = world.Subjects.Create();

        var firstAlive = world.Subjects.IsAlive(first);
        var reusedAlive = world.Subjects.IsAlive(reused);

        Assert.IsFalse(firstAlive);
        Assert.IsTrue(reusedAlive);
        Assert.AreEqual(first.Index, reused.Index);
        Assert.AreNotEqual(first.Generation, reused.Generation);
    }

    [Test]
    public void Destroy_RemovesComponents()
    {
        var world = new World(new EventQueue());
        var health = world.Components<int>();
        var subject = world.Subjects.Create();
        health.Add(subject, 100);

        world.Subjects.Destroy(subject);

        var hasHealth = health.Has(subject);

        Assert.IsFalse(hasHealth);
        Assert.AreEqual(0, health.Count);
    }

    [Test]
    public void Destroy_DeadSubject_Throws()
    {
        var world = new World(new EventQueue());
        var subject = world.Subjects.Create();
        world.Subjects.Destroy(subject);

        Assert.Throws<InvalidOperationException>(() => world.Subjects.Destroy(subject));
    }

    [Test]
    public void CreateAndDestroy_EnqueueLifecycleEvents()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var receiver = new RecordingReceiver();

        var subject = world.Subjects.Create();
        world.Subjects.Destroy(subject);
        queue.Commit();
        queue.Dispatch(receiver);

        Assert.AreEqual(new[] { $"created {subject}", $"destroyed {subject}" }, receiver.Log);
    }

    [Test]
    public void Components_SameType_ReturnsSameStore()
    {
        var world = new World(new EventQueue());

        var first = world.Components<int>();
        var second = world.Components<int>();

        Assert.AreSame(first, second);
    }
}
