using System.Collections.Generic;
using NUnit.Framework;

namespace Nert.Foundation.Tests;

public sealed class SubjectIdTests
{
    [Test]
    public void Equality_RequiresSameIndexAndGeneration()
    {
        Assert.AreEqual(new SubjectId(5, 1), new SubjectId(5, 1));
        Assert.AreNotEqual(new SubjectId(5, 1), new SubjectId(5, 2));
        Assert.AreNotEqual(new SubjectId(5, 1), new SubjectId(6, 1));
    }

    [Test]
    public void ReusedIndex_IsDistinctDictionaryKey()
    {
        var models = new Dictionary<SubjectId, string>
        {
            [new SubjectId(5, 1)] = "old",
            [new SubjectId(5, 2)] = "new",
        };

        Assert.AreEqual(2, models.Count);
        Assert.AreEqual("old", models[new SubjectId(5, 1)]);
        Assert.AreEqual("new", models[new SubjectId(5, 2)]);
    }
}
