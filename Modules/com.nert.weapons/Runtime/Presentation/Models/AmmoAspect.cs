using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class AmmoAspect
    : Model<AmmoSnapshot>
    , IEventHandler<MagazineInsertedEvent>
    , IEventHandler<MagazineEjectedEvent>
    , IEventHandler<ReloadStartedEvent>
    , IEventHandler<ReloadFinishedEvent>
{
    private readonly ModelRegistry _registry;
    private Model.Handle<MagazineModel> _magazineHandle;
    private bool _reloading;

    public AmmoAspect(SubjectId weapon, IWeaponReader reader, ModelRegistry registry) : base(weapon, default)
    {
        _registry = registry;
        var magazine = reader.ReadInserted(weapon);
        if (magazine != default) _magazineHandle = registry.Acquire<MagazineModel>(magazine);

        _reloading = reader.IsReloading(weapon);
        Current = Build();
    }

    public SubjectId Magazine => _magazineHandle == null ? default : _magazineHandle.Model.Subject;

    public void Handle(Revision revision, in MagazineInsertedEvent @event)
    {
        var next = _registry.Acquire<MagazineModel>(@event.Magazine);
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

    protected override void Compose()
    {
        var next = Build();
        if (next != Current) Current = next;
    }

    protected override void OnReleased()
    {
        _magazineHandle?.Dispose();
        _magazineHandle = null;
    }

    private AmmoSnapshot Build()
    {
        var magazine = _magazineHandle == null ? default : _magazineHandle.Model.Current;
        return new AmmoSnapshot(magazine.Rounds, magazine.Capacity, _reloading);
    }
}
