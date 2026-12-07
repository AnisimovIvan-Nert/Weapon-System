using Nert.Simulation;
using NUnit.Framework;

namespace Nert.Weapons.Tests;

internal static class LinkAssert
{
    public static void Consistent(World world)
    {
        var inserted = world.Components<InsertedMagazine>();
        var insertedIn = world.Components<InsertedIn>();
        Assert.AreEqual(inserted.Count, insertedIn.Count);
        for (var i = 0; i < inserted.Count; i++)
        {
            var weapon = inserted.SubjectAt(i);
            var magazine = inserted.ValueAt(i).Magazine;
            Assert.AreEqual(weapon, insertedIn.Read(magazine).Weapon);
        }

        var attachedTo = world.Components<AttachedTo>();
        var attachedMods = world.Components<AttachedMods>();
        var mounted = 0;
        for (var i = 0; i < attachedMods.Count; i++)
        {
            var weapon = attachedMods.SubjectAt(i);
            var mods = attachedMods.ValueAt(i);
            for (var slot = 0; slot < ModSlots.Count; slot++)
            {
                var mod = mods[(ModSlot)slot];
                if (mod == default)
                {
                    continue;
                }

                mounted++;
                var expected = new AttachedTo(weapon, (ModSlot)slot);
                Assert.AreEqual(expected, attachedTo.Read(mod));
            }
        }

        Assert.AreEqual(attachedTo.Count, mounted);
    }
}
