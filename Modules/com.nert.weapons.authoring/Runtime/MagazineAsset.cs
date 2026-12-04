using UnityEngine;

namespace Nert.Weapons.Authoring;

[CreateAssetMenu(menuName = "Nert/Weapons/Magazine", fileName = "Magazine")]
public sealed class MagazineAsset : ContentAsset
{
    [SerializeField] [Min(1)] private int _capacity = 7;

    public override void AddTo(WeaponCatalog catalog)
    {
        var definition = new MagazineDefinition(Id, _capacity);
        catalog.Add(DisplayName, in definition);
    }
}
