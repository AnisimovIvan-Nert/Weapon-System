using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class WeaponModel
    : Model
    , IWeaponModel
    , IEventHandler<MagazineInsertedEvent>
    , IEventHandler<MagazineEjectedEvent>
    , IEventHandler<ReloadStartedEvent>
    , IEventHandler<ReloadFinishedEvent>
    , IEventHandler<StatsChangedEvent>
    , IEventHandler<ModAttachedEvent>
    , IEventHandler<ModDetachedEvent>
{
    private readonly ModelRegistry _registry;
    private readonly Model.Handle<IModAspect>[] _modHandles = new Model.Handle<IModAspect>[ModSlots.Count];
    private Model.Handle<IAmmoAspect> _magazineHandle;
    private AmmoSnapshot _ammo;
    private StatsSnapshot _stats;
    private ModsSnapshot _mods;
    private bool _reloading;
    private bool _modsDirty = true;

    public WeaponModel(SubjectId weapon, IWeaponReader reader, ModelRegistry registry) : base(weapon)
    {
        _registry = registry;
        var magazine = reader.ReadInserted(weapon);
        if (magazine != default) _magazineHandle = registry.Acquire<IAmmoAspect>(magazine);

        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            var mod = reader.ReadAttached(weapon, (ModSlot)slot);
            if (mod != default) _modHandles[slot] = registry.Acquire<IModAspect>(mod);
        }

        _reloading = reader.IsReloading(weapon);
        _stats = reader.ReadStats(weapon);
        Compose();
    }

    public AmmoSnapshot Ammo => _ammo;
    public StatsSnapshot Stats => _stats;
    public ModsSnapshot Mods => _mods;
    public SubjectId Magazine => _magazineHandle == null ? default : _magazineHandle.Model.Subject;

    public bool TryReadMod(ModSlot slot, out ModSnapshot mod)
    {
        var handle = _modHandles[(int)slot];
        mod = handle == null ? default : handle.Model.Mod;
        return handle != null;
    }

    public void Handle(Revision revision, in MagazineInsertedEvent @event)
    {
        var next = _registry.Acquire<IAmmoAspect>(@event.Magazine);
        _magazineHandle?.Dispose();
        _magazineHandle = next;
    }

    public void Handle(Revision revision, in MagazineEjectedEvent @event)
    {
        _magazineHandle?.Dispose();
        _magazineHandle = null;
    }

    public void Handle(Revision revision, in ReloadStartedEvent @event) => _reloading = true;

    public void Handle(Revision revision, in ReloadFinishedEvent @event) => _reloading = false;

    public void Handle(Revision revision, in StatsChangedEvent @event)
    {
        var stats = new StatsSnapshot(@event.ReloadTicks, @event.Suppressed);
        Set(ref _stats, stats);
    }

    public void Handle(Revision revision, in ModAttachedEvent @event)
    {
        var slot = (int)@event.Slot;
        var next = _registry.Acquire<IModAspect>(@event.Mod);
        _modHandles[slot]?.Dispose();
        _modHandles[slot] = next;
        _modsDirty = true;
    }

    public void Handle(Revision revision, in ModDetachedEvent @event)
    {
        var slot = (int)@event.Slot;
        _modHandles[slot]?.Dispose();
        _modHandles[slot] = null;
        _modsDirty = true;
    }

    protected override void Compose()
    {
        var magazine = _magazineHandle == null ? default : _magazineHandle.Model.Ammo;
        var ammo = new AmmoSnapshot(magazine.Rounds, magazine.Capacity, _reloading);
        Set(ref _ammo, ammo);
        if (!_modsDirty)
        {
            return;
        }

        _modsDirty = false;
        var attached = 0;
        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            if (_modHandles[slot] != null) attached++;
        }

        var mods = new ModsSnapshot(attached, _mods.Changes + 1);
        Set(ref _mods, mods);
    }

    protected override void OnReleased()
    {
        _magazineHandle?.Dispose();
        _magazineHandle = null;
        for (var slot = 0; slot < ModSlots.Count; slot++)
        {
            _modHandles[slot]?.Dispose();
            _modHandles[slot] = null;
        }
    }
}
