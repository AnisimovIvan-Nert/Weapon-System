using UnityEngine;

namespace Nert.Weapons.Authoring;

[CreateAssetMenu(menuName = "Nert/Weapons/Firearm", fileName = "Firearm")]
public sealed class FirearmAsset : ContentAsset
{
    [SerializeField] [Min(0f)] private float _reloadSeconds = 1.5f;

    public override void AddTo(WeaponCatalog catalog)
    {
        var milliseconds = Mathf.RoundToInt(_reloadSeconds * 1000f);
        var definition = new FirearmDefinition(Id, milliseconds);
        catalog.Add(DisplayName, in definition);
    }
}
