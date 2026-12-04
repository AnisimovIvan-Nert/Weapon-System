using Nert.Foundation;

namespace Nert.Simulation;

public sealed partial class ComponentStore<T>
{
    private readonly struct Change(ChangeKind kind, SubjectId subject, T value, int dense)
    {
        public ChangeKind Kind { get; } = kind;
        public SubjectId Subject { get; } = subject;
        public T Value { get; } = value;
        public int Dense { get; } = dense;
    }
}
