using System.Collections.Generic;
using Nert.Foundation;
using Nert.Presentation;
using Nert.Simulation;

namespace Nert.Weapons.Sandbox;

public sealed class SandboxWeapon
{
    private readonly List<SubjectId> _mods = [];
    private readonly WeaponCommands _commands;
    private readonly WeaponReader _reader;

    public SandboxWeapon(World world, ModelRegistry models, WeaponCatalog catalog, LoadoutDefinition definition)
    {
        world.Systems.Add(new ReloadSystem());
        WeaponRules.Register(world);
        _commands = new WeaponCommands(world);
        _reader = new WeaponReader(world);
        WeaponModels.Register(models, _reader);

        var spawner = new WeaponSpawner(world);
        var loadout = spawner.SpawnLoadout(catalog, definition);
        Pistol = loadout.Firearm;
        Inventory = loadout.Inventory;
        CollectMods(loadout.Stored);
        CollectMods(loadout.Attached);
    }

    public SubjectId Pistol { get; }
    public SubjectId Inventory { get; }
    public IReadOnlyList<SubjectId> Mods => _mods;

    public ContentId ContentOf(SubjectId mod) => _reader.ReadMod(mod).Content;

    public void Fire()
    {
        _commands.Fire(Pistol);
    }

    public void StartReload()
    {
        _commands.StartReload(Pistol);
    }

    public void ToggleMod(SubjectId mod)
    {
        var slot = _reader.ReadMod(mod).Slot;
        var attached = _reader.ReadAttached(Pistol, slot);
        if (attached == mod) _commands.Detach(Pistol, slot);
        else _commands.Attach(Pistol, mod);
    }

    private void CollectMods(IReadOnlyList<SubjectId> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var kind = _reader.ReadKind(items[i]);
            if (kind == ItemKind.Mod) _mods.Add(items[i]);
        }
    }
}
