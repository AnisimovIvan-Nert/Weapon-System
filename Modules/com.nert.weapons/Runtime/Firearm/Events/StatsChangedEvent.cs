using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct StatsChangedEvent(SubjectId Target, int ReloadTicks, bool Suppressed) : ISubjectEvent;
