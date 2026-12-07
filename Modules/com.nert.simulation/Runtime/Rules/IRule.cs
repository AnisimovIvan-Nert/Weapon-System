namespace Nert.Simulation;

public interface IRule<TOperation>
    where TOperation : struct, IOperation
{
    Verdict Check(WorldContext world, in TOperation operation);
}
