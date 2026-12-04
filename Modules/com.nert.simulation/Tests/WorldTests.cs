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

        var first = world.Create();
        var second = world.Create();

        var firstAlive = world.IsAlive(first);
        var secondAlive = world.IsAlive(second);
        var defaultAlive = world.IsAlive(default);

        Assert.AreNotEqual(first, second);
        Assert.IsTrue(firstAlive);
        Assert.IsTrue(secondAlive);
        Assert.IsFalse(defaultAlive);
        Assert.AreEqual(2, world.Count);
    }

    [Test]
    public void Destroy_ReusesIndexWithNewGeneration()
    {
        var world = new World(new EventQueue());
        var first = world.Create();

        world.Destroy(first);
        var reused = world.Create();

        var firstAlive = world.IsAlive(first);
        var reusedAlive = world.IsAlive(reused);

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
        var subject = world.Create();
        health.Add(subject, 100);

        world.Destroy(subject);

        var hasHealth = health.Has(subject);

        Assert.IsFalse(hasHealth);
        Assert.AreEqual(0, health.Count);
    }

    [Test]
    public void Destroy_DeadSubject_Throws()
    {
        var world = new World(new EventQueue());
        var subject = world.Create();
        world.Destroy(subject);

        Assert.Throws<InvalidOperationException>(() => world.Destroy(subject));
    }

    [Test]
    public void CreateAndDestroy_EnqueueLifecycleEvents()
    {
        var queue = new EventQueue();
        var world = new World(queue);
        var sink = new RecordingSink();

        var subject = world.Create();
        world.Destroy(subject);
        queue.Commit();
        queue.Dispatch(sink);

        Assert.AreEqual(new[] { $"created {subject}", $"destroyed {subject}" }, sink.Log);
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
