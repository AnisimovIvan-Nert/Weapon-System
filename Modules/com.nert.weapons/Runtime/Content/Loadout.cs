using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Weapons;

public sealed record Loadout(
    SubjectId Inventory,
    SubjectId Firearm,
    SubjectId Magazine,
    IReadOnlyList<SubjectId> Stored,
    IReadOnlyList<SubjectId> Attached);
