using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class ModModel(SubjectId mod, ModSnapshot initial) : Model(mod), IModModel
{
    public ModSnapshot Mod { get; } = initial;
}
