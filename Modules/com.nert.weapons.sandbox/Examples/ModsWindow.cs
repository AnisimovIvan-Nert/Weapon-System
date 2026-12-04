using Nert.Foundation;
using Nert.Presentation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class ModsWindow : AspectWindow<IModsAspect>
{
    private readonly Label[] _slots = new Label[ModSlots.Count];
    private readonly WeaponCatalog _catalog;
    private IModsAspect _model;

    public ModsWindow(ModelRegistry registry, SubjectId weapon, WeaponCatalog catalog) : base(registry, weapon, "Mods")
    {
        _catalog = catalog;
        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var label = new Label();
            label.AddToClassList("mods__slot");
            Body.Add(label);
            _slots[slot] = label;
        }
    }

    protected override void Bind(IModsAspect model)
    {
        _model = model;
        var mods = model.Observe(aspect => aspect.Mods, Show);
        Track(mods);
    }

    private void Show(ModsSnapshot mods)
    {
        for (var slot = 0; slot < _slots.Length; slot++)
        {
            var modSlot = (ModSlot)slot;
            var mounted = _model.TryReadMod(modSlot, out var mod);
            var name = mounted ? _catalog.NameOf(mod.Content) : "—";
            _slots[slot].text = $"{modSlot}: {name}";
        }
    }
}
