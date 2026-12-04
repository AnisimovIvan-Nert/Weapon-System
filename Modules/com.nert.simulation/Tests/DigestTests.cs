using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Simulation.Tests;

public sealed class DigestTests
{
    [Test]
    public void SameBuild_SameDigest()
    {
        var first = Build();
        var second = Build();

        var firstDigest = first.Digest();
        var secondDigest = second.Digest();

        Assert.AreEqual(firstDigest, secondDigest);
    }

    [Test]
    public void ChangedComponent_ChangesDigest()
    {
        var world = Build();
        var before = world.Digest();
        var subject = world.Components<Health>().SubjectAt(0);

        var damage = new DamageOperation(subject, 1);
        world.Execute(ref damage);
        var after = world.Digest();

        Assert.AreNotEqual(before, after);
    }

    [Test]
    public void EmptyStore_DoesNotChangeDigest()
    {
        var world = Build();
        var before = world.Digest();

        world.Components<Frozen>();
        var after = world.Digest();

        Assert.AreEqual(before, after);
    }

    [Test]
    public void EventDigest_DependsOnOrder()
    {
        var subject = new SubjectId(1, 1);
        var first = new EventDigest();
        var second = new EventDigest();

        first.Receive(new Revision(1), new HealthChangedEvent(subject, 1));
        first.Receive(new Revision(2), new HealthChangedEvent(subject, 2));
        second.Receive(new Revision(1), new HealthChangedEvent(subject, 2));
        second.Receive(new Revision(2), new HealthChangedEvent(subject, 1));

        Assert.AreNotEqual(first.Value, second.Value);
    }

    private static World Build()
    {
        var world = new World(new EventQueue());
        OperationTests.Spawn(world, 10);
        OperationTests.Spawn(world, 20);
        return world;
    }
}
