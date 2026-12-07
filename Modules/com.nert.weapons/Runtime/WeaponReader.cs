using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public sealed class WeaponReader(World world) : IWeaponReader
{
    private readonly WorldContext _context = world.Context;
    private readonly ComponentStore<Firearm> _firearms = world.Components<Firearm>();
    private readonly ComponentStore<Magazine> _magazines = world.Components<Magazine>();
    private readonly ComponentStore<InsertedMagazine> _inserted = world.Components<InsertedMagazine>();
    private readonly ComponentStore<Reloading> _reloading = world.Components<Reloading>();
    private readonly ComponentStore<Inventory> _inventories = world.Components<Inventory>();
    private readonly ComponentStore<Mod> _mods = world.Components<Mod>();
    private readonly ComponentStore<WeaponStats> _stats = world.Components<WeaponStats>();

    public AmmoSnapshot ReadAmmo(SubjectId weapon)
    {
        var magazine = ReadInserted(weapon);
        var reloading = _reloading.Has(weapon);
        var loaded = magazine == default ? default : ReadMagazine(magazine);
        return new AmmoSnapshot(loaded.Rounds, loaded.Capacity, reloading);
    }

    public bool IsFirearm(SubjectId subject) => _firearms.Has(subject);

    public bool IsInventory(SubjectId subject) => _inventories.Has(subject);

    public SubjectId ReadInserted(SubjectId weapon)
        => _inserted.Has(weapon) ? _inserted.Read(weapon).Magazine : default;

    public bool IsReloading(SubjectId weapon) => _reloading.Has(weapon);

    public MagazineSnapshot ReadMagazine(SubjectId magazine)
    {
        var state = _magazines.Read(magazine);
        return new MagazineSnapshot(state.Rounds, state.Capacity);
    }

    public int ReadCapacity(SubjectId inventory) => _inventories.Read(inventory).Capacity;

    public SubjectId ReadSlot(SubjectId inventory, int slot) => ItemQueries.FindInSlot(_context, inventory, slot);

    public ItemKind ReadKind(SubjectId item) => ItemQueries.KindOf(_context, item);

    public ModSnapshot ReadMod(SubjectId mod)
    {
        var state = _mods.Read(mod);
        return new ModSnapshot(state.Content, state.Slot);
    }

    public SubjectId ReadAttached(SubjectId weapon, ModSlot slot) => ItemQueries.FindAttached(_context, weapon, slot);

    public StatsSnapshot ReadStats(SubjectId weapon)
    {
        var stats = _stats.Read(weapon);
        return new StatsSnapshot(stats.ReloadTicks, stats.Suppressed);
    }
}
