namespace Nert.Simulation;

internal sealed partial class SubjectPool
{
    private readonly struct Change(ChangeKind kind, int index, bool reused)
    {
        public ChangeKind Kind { get; } = kind;
        public int Index { get; } = index;
        public bool Reused { get; } = reused;
    }
}
