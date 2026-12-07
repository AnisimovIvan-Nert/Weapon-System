namespace Nert.Simulation;

public interface IScheduleListener
{
    void Scheduled<TOperation>(long tick, in TOperation operation)
        where TOperation : struct, IOperation;
}
