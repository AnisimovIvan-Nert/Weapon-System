using System;
using NUnit.Framework;

namespace Nert.Foundation.Tests;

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
        var receiver = new RecordingReceiver();

        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Enqueue(new AmmoChangedEvent(Magazine, 6));
        queue.Commit();
        queue.Enqueue(new ShotFiredEvent(Pistol, 5));
        queue.Enqueue(new SubjectDestroyedEvent(Magazine));
        queue.Commit();
        queue.Dispatch(receiver);

        CollectionAssert.AreEqual(
            new[] { "r1 shot 1:6", "r1 ammo 2:6", "r2 shot 1:5", "r2 destroyed 2" },
            receiver.Log);
    }

    [Test]
    public void Dispatch_ClearsCommittedEvents()
    {
        var queue = new EventQueue();
        var receiver = new RecordingReceiver();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();

        queue.Dispatch(receiver);
        queue.Dispatch(receiver);

        Assert.AreEqual(1, receiver.Log.Count);
        Assert.AreEqual(0, queue.CommittedCount);
        Assert.AreEqual(new Revision(1), queue.Revision);
    }

    [Test]
    public void Rollback_DiscardsStagedEventsAndKeepsRevision()
    {
        var queue = new EventQueue();
        var receiver = new RecordingReceiver();

        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();
        queue.Enqueue(new ShotFiredEvent(Pistol, 5));
        queue.Enqueue(new AmmoChangedEvent(Magazine, 5));
        queue.Rollback();
        queue.Enqueue(new AmmoChangedEvent(Magazine, 7));
        queue.Commit();
        queue.Dispatch(receiver);

        CollectionAssert.AreEqual(new[] { "r1 shot 1:6", "r2 ammo 2:7" }, receiver.Log);
    }

    [Test]
    public void Dispatch_WithStagedEvents_Throws()
    {
        var queue = new EventQueue();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));

        Assert.Throws<InvalidOperationException>(() => queue.Dispatch(new RecordingReceiver()));
        Assert.AreEqual(1, queue.StagedCount);
    }

    [Test]
    public void Enqueue_DuringDispatch_ThrowsAndClearsQueue()
    {
        var queue = new EventQueue();
        queue.Enqueue(new ShotFiredEvent(Pistol, 6));
        queue.Commit();

        Assert.Throws<InvalidOperationException>(() => queue.Dispatch(new ReenteringReceiver(queue)));
        Assert.AreEqual(0, queue.CommittedCount);
        Assert.AreEqual(0, queue.StagedCount);
    }

    [Test]
    public void EnqueueCommitDispatch_AfterWarmUp_DoesNotAllocate()
    {
        var queue = new EventQueue();
        var receiver = new CountingReceiver();
        RunFrames(queue, receiver, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(queue, receiver, 1000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.AreEqual(0L, allocated);
        Assert.AreEqual(8 * 3 + 1000 * 3, receiver.Count);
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
