using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nert.Weapons.Authoring;

[CreateAssetMenu(menuName = "Nert/Weapons/Loadout", fileName = "Loadout")]
public sealed partial class LoadoutAsset : ScriptableObject
{
    [SerializeField] [Min(1)] private int _inventorySlots = 6;
    [SerializeField] private FirearmAsset _firearm;
    [SerializeField] private MagazineAsset _magazine;
    [SerializeField] [Min(0)] private int _magazineRounds = 7;
    [SerializeField] private StoredItem[] _stored = Array.Empty<StoredItem>();
    [SerializeField] private ModAsset[] _attached = Array.Empty<ModAsset>();

    public WeaponCatalog CreateCatalog()
    {
        var catalog = new WeaponCatalog();
        var added = new HashSet<ContentAsset>();
        var firearm = Require(_firearm, "firearm");
        Add(catalog, added, firearm);
        if (_magazine != null) Add(catalog, added, _magazine);

        for (var i = 0; i < _stored.Length; i++)
        {
            var item = Require(_stored[i].item, "stored item");
            Add(catalog, added, item);
        }

        for (var i = 0; i < _attached.Length; i++)
        {
            var mod = Require(_attached[i], "attached mod");
            Add(catalog, added, mod);
        }

        return catalog;
    }

    public LoadoutDefinition ToDefinition()
    {
        var firearm = Require(_firearm, "firearm");
        var magazine = _magazine == null ? default : _magazine.Id;
        var stored = new LoadoutItem[_stored.Length];
        for (var i = 0; i < stored.Length; i++)
        {
            var item = Require(_stored[i].item, "stored item");
            stored[i] = new LoadoutItem(item.Id, _stored[i].rounds);
        }

        var attached = new ContentId[_attached.Length];
        for (var i = 0; i < attached.Length; i++)
        {
            var mod = Require(_attached[i], "attached mod");
            attached[i] = mod.Id;
        }

        return new LoadoutDefinition(_inventorySlots, firearm.Id, magazine, _magazineRounds, stored, attached);
    }

    private static void Add(WeaponCatalog catalog, HashSet<ContentAsset> added, ContentAsset asset)
    {
        if (added.Add(asset)) asset.AddTo(catalog);
    }

    private TAsset Require<TAsset>(TAsset asset, string role)
        where TAsset : ContentAsset
        => asset != null ? asset : throw new InvalidOperationException($"Loadout {name} has an empty {role} reference");
}
