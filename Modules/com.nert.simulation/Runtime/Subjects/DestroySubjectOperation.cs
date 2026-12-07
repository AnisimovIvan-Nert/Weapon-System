using Nert.Foundation;

namespace Nert.Simulation;

public readonly struct DestroySubjectOperation(SubjectId subject) : IOperation
{
    public const int NotAliveReason = -2;

    public Verdict Validate(WorldContext world)
        => world.Subjects.IsAlive(subject) ? Verdict.Accept : Verdict.Reject(subject, NotAliveReason);

    public bool Execute(WorldContext world)
    {
        world.Subjects.Destroy(subject);
        return true;
    }
}
