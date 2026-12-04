using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct DryFiredEvent(SubjectId Target) : ISubjectEvent;
