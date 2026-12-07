using System;
using System.Collections.Generic;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class ComponentStoreTests
{
    [Test]
    public void Get_ReturnsReferenceToStoredComponent()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var subject = world.Subjects.Create();
        store.Add(subject, 7);

        store.Write(subject)--;

        var value = store.Read(subject);
        Assert.AreEqual(6, value);
    }

    [Test]
    public void Remove_KeepsOtherComponents()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var first = world.Subjects.Create();
        var second = world.Subjects.Create();
        var third = world.Subjects.Create();
        store.Add(first, 1);
        store.Add(second, 2);
        store.Add(third, 3);

        var removed = store.Remove(first);
        var removedAgain = store.Remove(first);
        var secondValue = store.Read(second);
        var thirdValue = store.Read(third);

        Assert.IsTrue(removed);
        Assert.IsFalse(removedAgain);
        Assert.AreEqual(2, store.Count);
        Assert.AreEqual(2, secondValue);
        Assert.AreEqual(3, thirdValue);
    }

    [Test]
    public void Has_StaleSubject_ReturnsFalse()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var stale = world.Subjects.Create();
        world.Subjects.Destroy(stale);
        var fresh = world.Subjects.Create();
        store.Add(fresh, 1);

        var hasStale = store.Has(stale);

        Assert.IsFalse(hasStale);
        Assert.Throws<KeyNotFoundException>(() => store.Read(stale));
    }

    [Test]
    public void Add_StaleSubject_ThrowsAndKeepsLiveComponent()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var stale = world.Subjects.Create();
        world.Subjects.Destroy(stale);
        var fresh = world.Subjects.Create();
        store.Add(fresh, 1);

        Assert.Throws<InvalidOperationException>(() => store.Add(stale, 2));
        var value = store.Read(fresh);

        Assert.AreEqual(1, value);
        Assert.AreEqual(1, store.Count);
    }

    [Test]
    public void Add_Twice_Throws()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var subject = world.Subjects.Create();
        store.Add(subject, 1);

        Assert.Throws<InvalidOperationException>(() => store.Add(subject, 2));
    }

    [Test]
    public void AddGetRemove_AfterWarmUp_DoesNotAllocate()
    {
        var world = new World(new EventQueue());
        var store = world.Components<int>();
        var subject = world.Subjects.Create();
        Cycle(store, subject, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Cycle(store, subject, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
    }

    private static void Cycle(ComponentStore<int> store, SubjectId subject, int times)
    {
        for (var i = 0; i < times; i++)
        {
            store.Add(subject, i);
            store.Write(subject)++;
            store.Remove(subject);
        }
    }
}
