namespace Nert.Simulation;

internal interface IUndoable
{
    void UndoLast();
    void ClearUndo();
}
