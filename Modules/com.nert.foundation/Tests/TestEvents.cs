namespace Nert.Foundation.Tests;

internal readonly record struct ShotFiredEvent(SubjectId Target, int AmmoLeft) : ISubjectEvent;

internal readonly record struct AmmoChangedEvent(SubjectId Target, int Count) : ISubjectEvent;
