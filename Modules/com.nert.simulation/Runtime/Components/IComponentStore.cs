using Nert.Events;

namespace Nert.Simulation;

internal interface IComponentStore : IUndoable
{
    bool Remove(SubjectId subject);
    ulong Digest();
}
