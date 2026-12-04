using NUnit.Framework;

namespace Nert.Foundation.Tests;

public sealed class RevisionTests
{
    [Test]
    public void Next_IncrementsValue()
    {
        Assert.AreEqual(new Revision(1), default(Revision).Next());
    }

    [Test]
    public void Comparison_UsesValue()
    {
        var older = new Revision(1);
        var newer = older.Next();

        Assert.IsTrue(older < newer);
        Assert.IsTrue(newer > older);
        Assert.IsTrue(newer >= older);
        Assert.IsTrue(older <= new Revision(1));
        Assert.Less(older.CompareTo(newer), 0);
        Assert.AreEqual(0, older.CompareTo(new Revision(1)));
    }
}
