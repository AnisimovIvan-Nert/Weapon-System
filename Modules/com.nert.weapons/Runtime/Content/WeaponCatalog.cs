using System;
using System.Collections.Generic;

namespace Nert.Weapons;

public sealed class WeaponCatalog
{
    private readonly Dictionary<ContentId, string> _names = new();
    private readonly Dictionary<ContentId, FirearmDefinition> _firearms = new();
    private readonly Dictionary<ContentId, MagazineDefinition> _magazines = new();
    private readonly Dictionary<ContentId, ModDefinition> _mods = new();

    public int Count => _names.Count;

    public void Add(string name, in FirearmDefinition firearm)
    {
        Require(firearm.ReloadMilliseconds >= 0, name, "has a negative reload time");
        Claim(firearm.Id, name);
        _firearms.Add(firearm.Id, firearm);
    }

    public void Add(string name, in MagazineDefinition magazine)
    {
        Require(magazine.Capacity > 0, name, "has no capacity");
        Claim(magazine.Id, name);
        _magazines.Add(magazine.Id, magazine);
    }

    public void Add(string name, in ModDefinition mod)
    {
        Require(mod.Slot is >= ModSlot.Muzzle and <= ModSlot.Magwell, name, "has an unknown slot");
        Require(mod.ReloadPercent is >= 0 and <= 100, name, "has a reload percent outside 0..100");
        Claim(mod.Id, name);
        _mods.Add(mod.Id, mod);
    }

    public bool Contains(ContentId id) => _names.ContainsKey(id);

    public string NameOf(ContentId id) => _names.TryGetValue(id, out var name) ? name : throw Missing(id, "content");

    public FirearmDefinition Firearm(ContentId id) => _firearms.TryGetValue(id, out var firearm) ? firearm : throw Missing(id, "firearm");

    public MagazineDefinition Magazine(ContentId id) => _magazines.TryGetValue(id, out var magazine) ? magazine : throw Missing(id, "magazine");

    public ModDefinition Mod(ContentId id) => _mods.TryGetValue(id, out var mod) ? mod : throw Missing(id, "mod");

    public bool TryGetMagazine(ContentId id, out MagazineDefinition magazine) => _magazines.TryGetValue(id, out magazine);

    public bool TryGetMod(ContentId id, out ModDefinition mod) => _mods.TryGetValue(id, out mod);

    private void Claim(ContentId id, string name)
    {
        if (id == default)
        {
            throw new InvalidOperationException($"Content {name} has no key");
        }

        if (_names.TryGetValue(id, out var existing))
        {
            throw new InvalidOperationException($"Content {name} reuses the key of {existing}");
        }

        _names.Add(id, name);
    }

    private static void Require(bool condition, string name, string problem)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("Content name is empty", nameof(name));
        }

        if (!condition)
        {
            throw new InvalidOperationException($"Content {name} {problem}");
        }
    }

    private Exception Missing(ContentId id, string kind)
    {
        var known = _names.TryGetValue(id, out var name) ? $"{name} is not a {kind}" : $"Unknown {kind} {id.Value:X16}";
        return new KeyNotFoundException(known);
    }
}
