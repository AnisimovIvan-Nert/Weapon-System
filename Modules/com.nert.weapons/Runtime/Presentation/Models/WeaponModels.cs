using Nert.Presentation;

namespace Nert.Weapons;

public static class WeaponModels
{
    public static void Register(ModelRegistry registry, IWeaponReader reader)
    {
        registry.Register(
            magazine => reader.ReadKind(magazine) == ItemKind.Magazine,
            magazine =>
            {
                var snapshot = reader.ReadMagazine(magazine);
                return new MagazineModel(magazine, snapshot);
            });
        registry.Register(
            mod => reader.ReadKind(mod) == ItemKind.Mod,
            mod =>
            {
                var snapshot = reader.ReadMod(mod);
                return new ModModel(mod, snapshot);
            });
        registry.Register(reader.IsFirearm, weapon => new WeaponModel(weapon, reader, registry));
        registry.Register(reader.IsInventory, inventory => new InventoryModel(inventory, reader, registry));
    }
}
