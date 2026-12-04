using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class MagazineModel(SubjectId magazine, MagazineSnapshot initial)
    : Model<MagazineSnapshot>(magazine, initial)
    , IEventHandler<RoundsChangedEvent>
{
    public void Handle(Revision revision, in RoundsChangedEvent @event)
        => Current = Current with { Rounds = @event.Rounds };
}
