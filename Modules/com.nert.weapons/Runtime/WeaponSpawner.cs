using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public sealed partial class WeaponSpawner(World world)
{
    private readonly WorldContext _context = world.Context;

    public SubjectId SpawnInventory(int capacity)
    {
        var spawn = new SpawnInventoryOperation(capacity);
        world.Execute(ref spawn);
        return spawn.Inventory;
    }

    public SubjectId SpawnMagazine(in MagazineDefinition magazine, int rounds)
    {
        var spawn = new SpawnMagazineOperation(magazine.Capacity, rounds);
        world.Execute(ref spawn);
        return spawn.Magazine;
    }

    public SubjectId SpawnFirearm(in FirearmDefinition firearm, SubjectId inventory)
    {
        var reloadTicks = world.Time.MillisecondsToTicks(firearm.ReloadMilliseconds);
        var spawn = new SpawnFirearmOperation(reloadTicks, inventory);
        world.Execute(ref spawn);
        return spawn.Weapon;
    }

    public SubjectId SpawnMod(in ModDefinition mod)
    {
        var spawn = new SpawnModOperation(mod);
        world.Execute(ref spawn);
        return spawn.Mod;
    }

    public Verdict Insert(SubjectId weapon, SubjectId magazine)
    {
        var insert = new InsertMagazineOperation(weapon, magazine);
        return world.Execute(ref insert);
    }

    public Verdict Store(SubjectId inventory, SubjectId item)
    {
        var slot = ItemQueries.FindFreeSlot(_context, inventory);
        var store = new StoreItemOperation(inventory, item, slot);
        return world.Execute(ref store);
    }

    public Verdict Attach(SubjectId weapon, SubjectId mod)
    {
        var attach = new AttachModOperation(weapon, mod);
        return world.Execute(ref attach);
    }
}
