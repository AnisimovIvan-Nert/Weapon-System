namespace Nert.Weapons.Tests;

internal static class TestContent
{
    public static readonly FirearmDefinition Pistol = new(ContentId.Of("test.pistol"), 50);
    public static readonly ModDefinition Suppressor = new(ContentId.Of("test.suppressor"), ModSlot.Muzzle, 0, true);
    public static readonly ModDefinition Compensator = new(ContentId.Of("test.compensator"), ModSlot.Muzzle, 0, false);
    public static readonly ModDefinition Funnel = new(ContentId.Of("test.funnel"), ModSlot.Magwell, 30, false);
    public static readonly WeaponCatalog Catalog = CreateCatalog();

    public static MagazineDefinition Magazine(int capacity) => new(ContentId.Of($"test.magazine.{capacity}"), capacity);

    private static WeaponCatalog CreateCatalog()
    {
        var catalog = new WeaponCatalog();
        catalog.Add("Pistol", in Pistol);
        catalog.Add("Suppressor", in Suppressor);
        catalog.Add("Compensator", in Compensator);
        catalog.Add("Funnel", in Funnel);
        return catalog;
    }
}
