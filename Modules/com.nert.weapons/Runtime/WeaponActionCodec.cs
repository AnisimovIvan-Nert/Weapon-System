using System;
using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

internal sealed class WeaponActionCodec<TOperation>(Func<SubjectId, TOperation> create) : IOperationCodec<TOperation>
    where TOperation : struct, IOperation, IWeaponAction
{
    public void Write(ref InputWriter writer, in TOperation operation)
    {
        writer.WriteSubject(operation.Weapon);
    }

    public TOperation Read(ref InputReader reader)
    {
        var weapon = reader.ReadSubject();
        return create(weapon);
    }
}
