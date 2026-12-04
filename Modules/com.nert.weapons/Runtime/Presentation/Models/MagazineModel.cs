using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class MagazineModel(SubjectId magazine, MagazineSnapshot initial)
    : Model(magazine)
    , IMagazineModel
    , IEventHandler<RoundsChangedEvent>
{
    private AmmoSnapshot _ammo = new(initial.Rounds, initial.Capacity, false);

    public AmmoSnapshot Ammo => _ammo;

    public void Handle(Revision revision, in RoundsChangedEvent @event)
        => Set(ref _ammo, _ammo with { Rounds = @event.Rounds });
}
