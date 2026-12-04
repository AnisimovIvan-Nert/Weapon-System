using Nert.Simulation;

namespace Nert.Weapons;

internal sealed class AttachModCodec : IOperationCodec<AttachModOperation>
{
    public void Write(ref InputWriter writer, in AttachModOperation operation)
    {
        writer.WriteSubject(operation.Weapon);
        writer.WriteSubject(operation.Mod);
    }

    public AttachModOperation Read(ref InputReader reader)
    {
        var weapon = reader.ReadSubject();
        var mod = reader.ReadSubject();
        return new AttachModOperation(weapon, mod);
    }
}
