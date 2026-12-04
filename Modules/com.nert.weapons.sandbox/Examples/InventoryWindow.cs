using System.Collections.Generic;
using Nert.Foundation;
using Nert.Presentation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class InventoryWindow : AspectWindow<IInventoryAspect>
{
    private readonly Label _summary = new();
    private readonly VisualElement _slots = new();
    private readonly List<VisualElement> _fills = [];
    private readonly List<Label> _captions = [];
    private readonly WeaponCatalog _catalog;
    private IInventoryAspect _model;

    public InventoryWindow(ModelRegistry registry, SubjectId inventory, WeaponCatalog catalog) : base(registry, inventory, "Inventory")
    {
        _catalog = catalog;
        _summary.AddToClassList("inventory__summary");
        Body.Add(_summary);
        Body.Add(_slots);
    }

    protected override void Bind(IInventoryAspect model)
    {
        _model = model;
        BuildSlots(model.Inventory.Capacity);
        var contents = model.Observe(aspect => aspect.Inventory, Show);
        Track(contents);
    }

    private void BuildSlots(int capacity)
    {
        _slots.Clear();
        _fills.Clear();
        _captions.Clear();

        for (var slot = 0; slot < capacity; slot++)
        {
            var row = new VisualElement();
            row.AddToClassList("inventory__slot");
            var bar = new VisualElement();
            bar.AddToClassList("inventory__bar");
            var fill = new VisualElement();
            fill.AddToClassList("inventory__fill");
            bar.Add(fill);
            row.Add(bar);
            var caption = new Label();
            caption.AddToClassList("inventory__caption");
            row.Add(caption);
            _slots.Add(row);
            _fills.Add(fill);
            _captions.Add(caption);
        }
    }

    private void Show(InventorySnapshot inventory)
    {
        _summary.text = $"Spare rounds: {inventory.Rounds}";

        for (var slot = 0; slot < _fills.Count; slot++)
        {
            _model.TryReadItem(slot, out var item);
            var magazine = item.Ammo;
            var fill = item.Kind == ItemKind.Magazine && magazine.Capacity > 0 ? 100f * magazine.Rounds / magazine.Capacity : 0f;
            _fills[slot].style.width = Length.Percent(fill);
            _captions[slot].text = Describe(item);
        }
    }

    private string Describe(SlotSnapshot item) => item.Kind switch
    {
        ItemKind.Magazine => $"{item.Ammo.Rounds} / {item.Ammo.Capacity}",
        ItemKind.Mod => _catalog.NameOf(item.Mod.Content),
        _ => "Empty"
    };
}
