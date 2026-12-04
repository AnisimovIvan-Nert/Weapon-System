using System;
using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

internal static class LoadoutSpawner
{
    public static Loadout Spawn(World world, Firearms firearms, WeaponCatalog catalog, LoadoutDefinition loadout)
    {
        Check(catalog, loadout);
        var inventory = firearms.SpawnInventory(loadout.InventorySlots);
        var firearmDefinition = catalog.Firearm(loadout.Firearm);
        var firearm = firearms.SpawnFirearm(in firearmDefinition, inventory);
        var magazine = default(SubjectId);

        if (loadout.Magazine != default)
        {
            var magazineDefinition = catalog.Magazine(loadout.Magazine);
            magazine = firearms.SpawnMagazine(in magazineDefinition, loadout.MagazineRounds);
            var inserted = firearms.Insert(firearm, magazine);
            Accept(inserted, catalog, loadout.Magazine, "insert");
        }

        var stored = new SubjectId[loadout.Stored.Count];
        for (var i = 0; i < stored.Length; i++)
        {
            var item = loadout.Stored[i];
            stored[i] = SpawnItem(firearms, catalog, item);
            var verdict = firearms.Store(inventory, stored[i]);
            Accept(verdict, catalog, item.Content, "store");
        }

        var attached = new SubjectId[loadout.Attached.Count];
        for (var i = 0; i < attached.Length; i++)
        {
            var definition = catalog.Mod(loadout.Attached[i]);
            attached[i] = firearms.SpawnMod(in definition);
            var attach = new AttachModOperation(firearm, attached[i]);
            var verdict = world.Execute(ref attach);
            Accept(verdict, catalog, definition.Id, "attach");
        }

        return new Loadout(inventory, firearm, magazine, stored, attached);
    }

    private static SubjectId SpawnItem(Firearms firearms, WeaponCatalog catalog, LoadoutItem item)
    {
        if (catalog.TryGetMagazine(item.Content, out var magazine))
        {
            return firearms.SpawnMagazine(in magazine, item.Rounds);
        }

        var mod = catalog.Mod(item.Content);
        return firearms.SpawnMod(in mod);
    }

    private static void Check(WeaponCatalog catalog, LoadoutDefinition loadout)
    {
        if (loadout.InventorySlots <= 0)
        {
            throw Invalid("needs at least one inventory slot");
        }

        _ = catalog.Firearm(loadout.Firearm);
        if (loadout.Magazine != default)
        {
            var magazine = catalog.Magazine(loadout.Magazine);
            CheckRounds(catalog, magazine, loadout.MagazineRounds);
        }

        if (loadout.Stored.Count > loadout.InventorySlots)
        {
            throw Invalid($"stores {loadout.Stored.Count} items in {loadout.InventorySlots} slots");
        }

        for (var i = 0; i < loadout.Stored.Count; i++)
        {
            var item = loadout.Stored[i];
            if (catalog.TryGetMagazine(item.Content, out var magazine))
            {
                CheckRounds(catalog, magazine, item.Rounds);
            }
            else if (!catalog.TryGetMod(item.Content, out _))
            {
                var name = DescribeContent(catalog, item.Content);
                throw Invalid($"stores {name}, but only magazines and mods fit an inventory");
            }
        }

        var occupied = new bool[ModsModel.SlotCount];
        for (var i = 0; i < loadout.Attached.Count; i++)
        {
            var mod = catalog.Mod(loadout.Attached[i]);
            if (occupied[(int)mod.Slot])
            {
                throw Invalid($"attaches two mods to the {mod.Slot} slot");
            }

            occupied[(int)mod.Slot] = true;
        }
    }

    private static void CheckRounds(WeaponCatalog catalog, in MagazineDefinition magazine, int rounds)
    {
        if (rounds < 0 || rounds > magazine.Capacity)
        {
            var name = catalog.NameOf(magazine.Id);
            throw Invalid($"loads {rounds} rounds into {name} of capacity {magazine.Capacity}");
        }
    }

    private static void Accept(Verdict verdict, WeaponCatalog catalog, ContentId content, string action)
    {
        if (!verdict.Accepted)
        {
            var name = catalog.NameOf(content);
            throw Invalid($"could not {action} {name}: reason {verdict.Reason}");
        }
    }

    private static string DescribeContent(WeaponCatalog catalog, ContentId content)
        => catalog.Contains(content) ? catalog.NameOf(content) : $"unknown content {content.Value:X16}";

    private static InvalidOperationException Invalid(string problem) => new($"Loadout {problem}");
}
