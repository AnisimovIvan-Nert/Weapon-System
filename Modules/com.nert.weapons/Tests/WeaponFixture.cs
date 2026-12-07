using Nert.Foundation;
using Nert.Presentation;
using Nert.Simulation;

namespace Nert.Weapons.Tests;

internal sealed class WeaponFixture
{
    public const int ReloadTicks = 3;
    public const int InventoryCapacity = 5;

    private MagazineDefinition _magazine;

    public WeaponFixture()
    {
        Events = new EventQueue();
        World = new World(Events);
        World.Systems.Add(new ReloadSystem());
        WeaponRules.Register(World);
        Firearms = new Firearms(World);
        Models = new ModelRegistry(Events);
        WeaponModels.Register(Models, Firearms);
    }

    public EventQueue Events { get; }
    public World World { get; }
    public Firearms Firearms { get; }
    public ModelRegistry Models { get; }
    public SubjectId Inventory { get; private set; }
    public SubjectId Loaded { get; private set; }

    public SubjectId SpawnPistol(int capacity = 7, int spares = 1)
    {
        _magazine = TestContent.Magazine(capacity);
        Inventory = Firearms.SpawnInventory(InventoryCapacity);
        var pistol = Firearms.SpawnFirearm(TestContent.Pistol, Inventory);
        Loaded = Firearms.SpawnMagazine(in _magazine, capacity);
        Firearms.Insert(pistol, Loaded);

        for (var i = 0; i < spares; i++)
        {
            AddSpare(capacity);
        }

        return pistol;
    }

    public SubjectId AddSpare(int rounds)
    {
        var magazine = Firearms.SpawnMagazine(in _magazine, rounds);
        Firearms.Store(Inventory, magazine);
        return magazine;
    }

    public SubjectId AddMod(in ModDefinition definition)
    {
        var mod = Firearms.SpawnMod(in definition);
        Firearms.Store(Inventory, mod);
        return mod;
    }

    public void Step(int ticks = 1)
    {
        for (var i = 0; i < ticks; i++)
        {
            World.Step();
        }
    }
}
