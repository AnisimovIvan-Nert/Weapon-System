using UnityEngine;

namespace Nert.Weapons.Authoring;

[CreateAssetMenu(menuName = "Nert/Weapons/Mod", fileName = "Mod")]
public sealed class ModAsset : ContentAsset
{
    [SerializeField] private ModSlot _slot;
    [SerializeField] [Range(0, 100)] private int _reloadPercent;
    [SerializeField] private bool _suppressor;

    public override void AddTo(WeaponCatalog catalog)
    {
        var definition = new ModDefinition(Id, _slot, _reloadPercent, _suppressor);
        catalog.Add(DisplayName, in definition);
    }
}
