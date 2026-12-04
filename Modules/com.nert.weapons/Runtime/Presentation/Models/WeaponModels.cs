using Nert.Presentation;

namespace Nert.Weapons;

public static class WeaponModels
{
    public static void Register(ModelRegistry registry, IWeaponReader reader)
    {
        registry.Register(magazine =>
        {
            var snapshot = reader.ReadMagazine(magazine);
            return new MagazineModel(magazine, snapshot);
        });
        registry.Register(mod =>
        {
            var snapshot = reader.ReadMod(mod);
            return new ModModel(mod, snapshot);
        });
        registry.Register(weapon =>
        {
            var snapshot = reader.ReadStats(weapon);
            return new StatsAspect(weapon, snapshot);
        });
        registry.Register(weapon => new AmmoAspect(weapon, reader, registry));
        registry.Register(weapon => new ModsModel(weapon, reader, registry));
        registry.Register(inventory => new InventoryModel(inventory, reader, registry));
    }
}
