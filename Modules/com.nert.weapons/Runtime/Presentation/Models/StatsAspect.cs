using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class StatsAspect(SubjectId weapon, StatsSnapshot initial)
    : Model<StatsSnapshot>(weapon, initial)
    , IEventHandler<StatsChangedEvent>
{
    public void Handle(Revision revision, in StatsChangedEvent @event)
        => Current = new StatsSnapshot(@event.ReloadTicks, @event.Suppressed);
}
