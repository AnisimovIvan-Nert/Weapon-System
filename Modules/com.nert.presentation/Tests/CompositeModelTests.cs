using System.Collections.Generic;
using Nert.Foundation;
using NUnit.Framework;

namespace Nert.Presentation.Tests;

public sealed class CompositeModelTests
{
    private static readonly SubjectId Holder = new(1, 1);
    private static readonly SubjectId First = new(2, 1);
    private static readonly SubjectId Second = new(3, 1);

    [Test]
    public void Compose_ChildChange_NotifiesParentInSameUpdate()
    {
        var links = CreateLinks();
        var registry = links.CreateRegistry();
        using var linkHandle = registry.Acquire<LinkModel>(Holder);
        var log = new List<int>();
        using var values = linkHandle.Model.Observe(value => value, log.Add);

        links.Add(First, 4);
        registry.Update();

        Assert.AreEqual(new[] { 1, 5 }, log);
    }

    [Test]
    public void Relink_DuringUpdate_ReadsNewChildWithoutCountingEventsTwice()
    {
        var links = CreateLinks();
        var registry = links.CreateRegistry();
        using var linkHandle = registry.Acquire<LinkModel>(Holder);

        links.Add(Second, 5);
        links.Link(Holder, Second);
        links.Add(Second, 7);
        registry.Update();
        var afterRelink = linkHandle.Model.Current;
        links.Add(Second, 1);
        registry.Update();

        Assert.AreEqual(22, afterRelink);
        Assert.AreEqual(23, linkHandle.Model.Current);
        Assert.AreEqual(Second, linkHandle.Model.Child);
    }

    [Test]
    public void Relink_ReleasesOldChildAndKeepsSharedOne()
    {
        var links = CreateLinks();
        var registry = links.CreateRegistry();
        using var secondHandle = registry.Acquire<ValueModel>(Second);
        var linkHandle = registry.Acquire<LinkModel>(Holder);
        var withFirst = registry.Count;

        links.Link(Holder, Second);
        registry.Update();
        var afterRelink = registry.Count;
        linkHandle.Dispose();
        var remaining = registry.Count;
        using var againHandle = registry.Acquire<ValueModel>(Second);

        Assert.AreEqual(3, withFirst);
        Assert.AreEqual(2, afterRelink);
        Assert.AreEqual(1, remaining);
        Assert.AreSame(secondHandle.Model, againHandle.Model);
    }

    [Test]
    public void Dispose_Parent_ReleasesChild()
    {
        var links = CreateLinks();
        var registry = links.CreateRegistry();
        var linkHandle = registry.Acquire<LinkModel>(Holder);
        var withChild = registry.Count;

        linkHandle.Dispose();

        Assert.AreEqual(2, withChild);
        Assert.AreEqual(0, registry.Count);
    }

    private static FakeLinks CreateLinks()
    {
        var links = new FakeLinks();
        links.Set(First, 1);
        links.Set(Second, 10);
        links.Link(Holder, First);
        return links;
    }
}
