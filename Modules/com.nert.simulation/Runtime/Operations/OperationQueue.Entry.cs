namespace Nert.Simulation;

internal sealed partial class OperationQueue
{
    private readonly struct Entry(IOperationBuffer buffer, int index)
    {
        public IOperationBuffer Buffer { get; } = buffer;
        public int Index { get; } = index;
    }
}
