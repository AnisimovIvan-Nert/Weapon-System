using Nert.Events;

namespace Nert.Weapons;

public readonly record struct DryFiredEvent(SubjectId Target) : ISubjectEvent;
