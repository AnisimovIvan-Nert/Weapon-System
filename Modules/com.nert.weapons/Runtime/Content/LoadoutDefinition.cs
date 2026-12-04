using System.Collections.Generic;

namespace Nert.Weapons;

public sealed record LoadoutDefinition(
    int InventorySlots,
    ContentId Firearm,
    ContentId Magazine,
    int MagazineRounds,
    IReadOnlyList<LoadoutItem> Stored,
    IReadOnlyList<ContentId> Attached);
