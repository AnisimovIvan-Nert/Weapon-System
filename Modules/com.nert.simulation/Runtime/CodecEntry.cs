namespace Nert.Simulation;

internal abstract class CodecEntry(int id)
{
    public int Id { get; } = id;

    public abstract void Schedule(ref InputReader reader, World world);
}

internal sealed class CodecEntry<TOperation>(int id, IOperationCodec<TOperation> codec) : CodecEntry(id)
    where TOperation : struct, IOperation
{
    public void Write(ref InputWriter writer, in TOperation operation)
    {
        codec.Write(ref writer, in operation);
    }

    public override void Schedule(ref InputReader reader, World world)
    {
        var operation = codec.Read(ref reader);
        world.Schedule(in operation);
    }
}
