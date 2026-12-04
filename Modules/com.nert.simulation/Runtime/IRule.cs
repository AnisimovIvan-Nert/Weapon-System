namespace Nert.Simulation;

public interface IRule<TOperation>
    where TOperation : struct, IOperation
{
    Verdict Check(World world, in TOperation operation);
}
