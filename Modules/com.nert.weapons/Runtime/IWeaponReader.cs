using Nert.Foundation;

namespace Nert.Weapons;

public interface IWeaponReader
{
    bool IsFirearm(SubjectId subject);
    bool IsInventory(SubjectId subject);
    SubjectId ReadInserted(SubjectId weapon);
    bool IsReloading(SubjectId weapon);
    MagazineSnapshot ReadMagazine(SubjectId magazine);
    int ReadCapacity(SubjectId inventory);
    SubjectId ReadSlot(SubjectId inventory, int slot);
    ItemKind ReadKind(SubjectId item);
    ModSnapshot ReadMod(SubjectId mod);
    SubjectId ReadAttached(SubjectId weapon, ModSlot slot);
    StatsSnapshot ReadStats(SubjectId weapon);
}
