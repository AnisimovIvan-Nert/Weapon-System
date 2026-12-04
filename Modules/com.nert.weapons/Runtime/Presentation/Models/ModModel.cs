using Nert.Foundation;
using Nert.Presentation;

namespace Nert.Weapons;

public sealed class ModModel(SubjectId mod, ModSnapshot initial) : Model<ModSnapshot>(mod, initial);
