using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

public sealed class WeaponCatalogTests
{
    [Test]
    public void ContentId_DependsOnlyOnKey()
    {
        var first = ContentId.Of("nert.suppressor");
        var second = ContentId.Of("nert.suppressor");
        var other = ContentId.Of("nert.compensator");

        Assert.AreEqual(511835341790929222UL, first.Value);
        Assert.AreEqual(first, second);
        Assert.AreNotEqual(first, other);
    }

    [Test]
    public void Add_ReusedKey_ThrowsWithBothNames()
    {
        var catalog = new WeaponCatalog();
        var suppressor = new ModDefinition(ContentId.Of("nert.muzzle"), ModSlot.Muzzle, 0, true);
        var magazine = new MagazineDefinition(ContentId.Of("nert.muzzle"), 7);
        catalog.Add("Suppressor", in suppressor);

        var error = Assert.Throws<InvalidOperationException>(() => catalog.Add("Magazine", in magazine));

        StringAssert.Contains("Magazine", error.Message);
        StringAssert.Contains("Suppressor", error.Message);
        Assert.AreEqual(1, catalog.Count);
    }

    [Test]
    public void Add_InvalidDefinitions_Throw()
    {
        var catalog = new WeaponCatalog();
        var id = ContentId.Of("nert.item");
        var noCapacity = new MagazineDefinition(id, 0);
        var negativeReload = new FirearmDefinition(id, -1);
        var unknownSlot = new ModDefinition(id, (ModSlot)7, 0, false);
        var tooFast = new ModDefinition(id, ModSlot.Magwell, 120, false);
        var noKey = new MagazineDefinition(default, 7);

        Assert.Throws<InvalidOperationException>(() => catalog.Add("Empty", in noCapacity));
        Assert.Throws<InvalidOperationException>(() => catalog.Add("Broken", in negativeReload));
        Assert.Throws<InvalidOperationException>(() => catalog.Add("Strange", in unknownSlot));
        Assert.Throws<InvalidOperationException>(() => catalog.Add("Instant", in tooFast));
        Assert.Throws<InvalidOperationException>(() => catalog.Add("Nameless", in noKey));
        Assert.Throws<ArgumentException>(() => catalog.Add(string.Empty, in noCapacity));
        Assert.AreEqual(0, catalog.Count);
    }

    [Test]
    public void Lookup_WrongKindOrUnknown_Throws()
    {
        var catalog = TestContent.Catalog;

        var wrongKind = Assert.Throws<KeyNotFoundException>(() => catalog.Magazine(TestContent.Pistol.Id));
        var unknown = Assert.Throws<KeyNotFoundException>(() => catalog.Mod(ContentId.Of("test.missing")));

        StringAssert.Contains("Pistol is not a magazine", wrongKind.Message);
        StringAssert.Contains("Unknown mod", unknown.Message);
    }
}
