using Nert.Foundation;
using Nert.Presentation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class ModsWindow : ModelWindow<ModsModel>
{
    private readonly Label[] _slots = new Label[ModsModel.SlotCount];
    private readonly WeaponCatalog _catalog;
    private ModsModel _model;

    public ModsWindow(ModelRegistry registry, SubjectId weapon, WeaponCatalog catalog) : base(registry, weapon, "Mods")
    {
        _catalog = catalog;
        for (var slot = 0; slot < ModsModel.SlotCount; slot++)
        {
            var label = new Label();
            label.AddToClassList("mods__slot");
            Body.Add(label);
            _slots[slot] = label;
        }
    }

    protected override void Bind(ModsModel model)
    {
        _model = model;
        var mods = model.Observe(snapshot => snapshot, Show);
        Track(mods);
    }

    private void Show(ModsSnapshot mods)
    {
        for (var slot = 0; slot < _slots.Length; slot++)
        {
            var modSlot = (ModSlot)slot;
            var mounted = _model.TryReadSlot(modSlot, out var mod);
            var name = mounted ? _catalog.NameOf(mod.Content) : "—";
            _slots[slot].text = $"{modSlot}: {name}";
        }
    }
}
