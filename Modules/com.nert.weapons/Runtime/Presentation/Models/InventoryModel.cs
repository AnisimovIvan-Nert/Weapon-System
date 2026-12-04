using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class InventoryModel
    : Model<InventorySnapshot>
    , IEventHandler<ItemStoredEvent>
    , IEventHandler<ItemTakenEvent>
{
    private readonly ModelRegistry _registry;
    private readonly Model.Handle<MagazineModel>[] _magazineHandles;
    private readonly Model.Handle<ModModel>[] _modHandles;
    private readonly int[] _magazineVersions;
    private bool _dirty;

    public InventoryModel(SubjectId inventory, IWeaponReader reader, ModelRegistry registry) : base(inventory, default)
    {
        _registry = registry;
        var capacity = reader.ReadCapacity(inventory);
        _magazineHandles = new Model.Handle<MagazineModel>[capacity];
        _modHandles = new Model.Handle<ModModel>[capacity];
        _magazineVersions = new int[capacity];

        for (var slot = 0; slot < capacity; slot++)
        {
            var item = reader.ReadSlot(inventory, slot);
            var kind = reader.ReadKind(item);
            Occupy(slot, item, kind);
        }

        _dirty = true;
        Compose();
    }

    public int Capacity => _magazineHandles.Length;

    public bool TryReadSlot(int slot, out SlotSnapshot item)
    {
        var magazineHandle = _magazineHandles[slot];
        var modHandle = _modHandles[slot];
        if (magazineHandle != null) item = new SlotSnapshot(ItemKind.Magazine, magazineHandle.Model.Current, default);
        else if (modHandle != null) item = new SlotSnapshot(ItemKind.Mod, default, modHandle.Model.Current);
        else item = default;

        return item.Kind != ItemKind.None;
    }

    public void Handle(Revision revision, in ItemStoredEvent @event)
    {
        Occupy(@event.Slot, @event.Item, @event.Kind);
        _dirty = true;
    }

    public void Handle(Revision revision, in ItemTakenEvent @event)
    {
        Vacate(@event.Slot);
        _dirty = true;
    }

    protected override void Compose()
    {
        var stored = 0;
        var rounds = 0;
        for (var slot = 0; slot < Capacity; slot++)
        {
            if (_modHandles[slot] != null) stored++;

            var handle = _magazineHandles[slot];
            if (handle == null)
            {
                continue;
            }

            var magazine = handle.Model;
            if (magazine.Version != _magazineVersions[slot])
            {
                _magazineVersions[slot] = magazine.Version;
                _dirty = true;
            }

            stored++;
            rounds += magazine.Current.Rounds;
        }

        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        Current = new InventorySnapshot(Capacity, stored, rounds, Current.Changes + 1);
    }

    protected override void OnReleased()
    {
        for (var slot = 0; slot < Capacity; slot++)
        {
            Vacate(slot);
        }
    }

    private void Occupy(int slot, SubjectId item, ItemKind kind)
    {
        var magazineHandle = kind == ItemKind.Magazine ? _registry.Acquire<MagazineModel>(item) : null;
        var modHandle = kind == ItemKind.Mod ? _registry.Acquire<ModModel>(item) : null;
        Vacate(slot);
        _magazineHandles[slot] = magazineHandle;
        _modHandles[slot] = modHandle;
    }

    private void Vacate(int slot)
    {
        _magazineHandles[slot]?.Dispose();
        _magazineHandles[slot] = null;
        _modHandles[slot]?.Dispose();
        _modHandles[slot] = null;
    }
}
