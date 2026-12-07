namespace Nert.Simulation;

public interface IOperation
{
    Verdict Validate(WorldContext world);
    bool Execute(WorldContext world);
}
