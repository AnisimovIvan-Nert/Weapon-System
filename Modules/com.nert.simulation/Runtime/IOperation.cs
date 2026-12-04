namespace Nert.Simulation;

public interface IOperation
{
    Verdict Validate(World world);
    bool Execute(World world);
}
