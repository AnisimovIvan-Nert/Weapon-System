namespace Nert.Simulation;

public interface IOperationCodec<TOperation>
    where TOperation : struct, IOperation
{
    void Write(ref InputWriter writer, in TOperation operation);
    TOperation Read(ref InputReader reader);
}
