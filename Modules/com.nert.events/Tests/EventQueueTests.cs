using System;
using NUnit.Framework;

namespace Nert.Events.Tests;

public sealed class EventQueueTests
{
    private static readonly SubjectId Pistol = new(1, 1);
    private static readonly SubjectId Magazine = new(2, 1);

    [Test]
    public void Commit_AdvancesRevisionOncePerCommit()
    {
        var queue = new EventQueue();

        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Enqueue(new ShotFiredEvent(Pistol, 5));
        var first = queue.Commit();
        var second = queue.Commit();

        Assert.AreEqual(new Revision(1), first);
        Assert.AreEqual(new Revision(2), second);
        Assert.AreEqual(second, queue.Revision);
        Assert.AreEqual(2, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);
    }

    [Test]
    public void Dispatch_DeliversEventsInEnqueueOrderAcrossTypes()
    {
        var queue = new EventQueue();
        var log = new EventLog();

        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Enqueue(new AmmoChangedEvent(Magazine, 6));
        queue.Commit();
        queue.Enqueue(new ShotFiredEvent(Pistol, 5));
        queue.Enqueue(new SubjectDestroyedEvent(Magazine));
        queue.Commit();
        queue.Dispatch(log);

        CollectionAssert.AreEqual(
            new[] { "r1 shot 1:6", "r1 ammo 2:6", "r2 shot 1:5", "r2 destroyed 2" },
            log.Entries);
    }

    [Test]
    public void Dispatch_ClearsCommittedEvents()
    {
        var queue = new EventQueue();
        var log = new EventLog();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();

        queue.Dispatch(log);
        queue.Dispatch(log);

        Assert.AreEqual(1, log.Entries.Count);
        Assert.AreEqual(0, queue.CommittedCount);
        Assert.AreEqual(new Revision(1), queue.Revision);
    }

    [Test]
    public void Rollback_DiscardsStagedEventsAndKeepsRevision()
    {
        var queue = new EventQueue();
        var log = new EventLog();

        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();
        queue.Enqueue(new ShotFiredEvent(Pistol, 5));
        queue.Enqueue(new AmmoChangedEvent(Magazine, 5));
        queue.Rollback();
        queue.Enqueue(new AmmoChangedEvent(Magazine, 7));
        queue.Commit();
        queue.Dispatch(log);

        CollectionAssert.AreEqual(new[] { "r1 shot 1:6", "r2 ammo 2:7" }, log.Entries);
    }

    [Test]
    public void Dispatch_WithStagedEvents_Throws()
    {
        var queue = new EventQueue();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));

        Assert.Throws<InvalidOperationException>(() => queue.Dispatch(new EventLog()));
        Assert.AreEqual(1, queue.StagedCount);
    }

    [Test]
    public void Enqueue_DuringDispatch_ThrowsAndClearsQueue()
    {
        var queue = new EventQueue();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();

        Assert.Throws<InvalidOperationException>(() => queue.Dispatch(new ReenteringEventReceiver(queue)));
        Assert.AreEqual(0, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);
    }

    [Test]
    public void EnqueueCommitDispatch_AfterWarmUp_DoesNotAllocate()
    {
        var queue = new EventQueue();
        var counter = new EventCounter();
        RunFrames(queue, counter, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(queue, counter, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
        Assert.AreEqual(8 * 3 + 1000 * 3, counter.Count);
    }

    private static void RunFrames(EventQueue queue, IEventReceiver receiver, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            queue.Enqueue(new ShotFiredEvent(Pistol, frame));
            queue.Enqueue(new AmmoChangedEvent(Magazine, frame));
            queue.Commit();
            queue.Enqueue(new ShotFiredEvent(Pistol, frame));
            queue.Enqueue(new SubjectDestroyedEvent(Magazine));
            queue.Rollback();
            queue.Enqueue(new ShotFiredEvent(Pistol, frame));
            queue.Commit();
            queue.Dispatch(receiver);
        }
    }
}
