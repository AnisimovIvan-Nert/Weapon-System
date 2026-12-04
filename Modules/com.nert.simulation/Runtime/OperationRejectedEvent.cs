using Nert.Foundation;

namespace Nert.Simulation;

public readonly record struct OperationRejectedEvent(SubjectId Target, int Reason) : ISubjectEvent;
