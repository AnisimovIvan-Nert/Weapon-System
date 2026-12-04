using Nert.Simulation;

namespace Nert.Weapons;

internal sealed class DetachModCodec : IOperationCodec<DetachModOperation>
{
    public void Write(ref InputWriter writer, in DetachModOperation operation)
    {
        writer.WriteSubject(operation.Weapon);
        writer.WriteInt((int)operation.Slot);
    }

    public DetachModOperation Read(ref InputReader reader)
    {
        var weapon = reader.ReadSubject();
        var slot = reader.ReadInt();
        return new DetachModOperation(weapon, (ModSlot)slot);
    }
}
