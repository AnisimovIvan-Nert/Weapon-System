using Nert.Events;

namespace Nert.Weapons;

public readonly record struct StatsChangedEvent(SubjectId Target, int ReloadTicks, bool Suppressed) : ISubjectEvent;
