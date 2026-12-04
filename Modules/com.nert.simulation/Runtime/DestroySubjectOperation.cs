using Nert.Foundation;

namespace Nert.Simulation;

public readonly struct DestroySubjectOperation(SubjectId subject) : IOperation
{
    public const int NotAliveReason = -2;

    public Verdict Validate(World world)
        => world.IsAlive(subject) ? Verdict.Accept : Verdict.Reject(subject, NotAliveReason);

    public bool Execute(World world)
    {
        world.Destroy(subject);
        return true;
    }
}
