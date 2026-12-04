using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class ModsModel
    : Model<ModsSnapshot>
    , IEventHandler<ModAttachedEvent>
    , IEventHandler<ModDetachedEvent>
{
    public const int SlotCount = (int)ModSlot.Magwell + 1;

    private readonly ModelRegistry _registry;
    private readonly Model.Handle<ModModel>[] _slotHandles = new Model.Handle<ModModel>[SlotCount];
    private bool _dirty;

    public ModsModel(SubjectId weapon, IWeaponReader reader, ModelRegistry registry) : base(weapon, default)
    {
        _registry = registry;
        for (var slot = 0; slot < SlotCount; slot++)
        {
            var mod = reader.ReadAttached(weapon, (ModSlot)slot);
            if (mod != default) _slotHandles[slot] = registry.Acquire<ModModel>(mod);
        }

        _dirty = true;
        Compose();
    }

    public bool TryReadSlot(ModSlot slot, out ModSnapshot mod)
    {
        var handle = _slotHandles[(int)slot];
        mod = handle == null ? default : handle.Model.Current;
        return handle != null;
    }

    public void Handle(Revision revision, in ModAttachedEvent @event)
    {
        var slot = (int)@event.Slot;
        var next = _registry.Acquire<ModModel>(@event.Mod);
        _slotHandles[slot]?.Dispose();
        _slotHandles[slot] = next;
        _dirty = true;
    }

    public void Handle(Revision revision, in ModDetachedEvent @event)
    {
        var slot = (int)@event.Slot;
        _slotHandles[slot]?.Dispose();
        _slotHandles[slot] = null;
        _dirty = true;
    }

    protected override void Compose()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        var attached = 0;
        for (var slot = 0; slot < SlotCount; slot++)
        {
            if (_slotHandles[slot] != null) attached++;
        }

        Current = new ModsSnapshot(attached, Current.Changes + 1);
    }

    protected override void OnReleased()
    {
        for (var slot = 0; slot < SlotCount; slot++)
        {
            _slotHandles[slot]?.Dispose();
            _slotHandles[slot] = null;
        }
    }
}
