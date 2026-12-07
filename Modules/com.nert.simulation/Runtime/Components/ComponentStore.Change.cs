using Nert.Foundation;

namespace Nert.Simulation;

public sealed partial class ComponentStore<TComponent>
{
    private readonly struct Change(ChangeKind kind, SubjectId subject, TComponent value, int dense)
    {
        public ChangeKind Kind { get; } = kind;
        public SubjectId Subject { get; } = subject;
        public TComponent Value { get; } = value;
        public int Dense { get; } = dense;
    }
}
