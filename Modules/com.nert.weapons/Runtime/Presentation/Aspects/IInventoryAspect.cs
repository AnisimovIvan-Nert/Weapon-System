using Nert.Presentation;

namespace Nert.Weapons;

public interface IInventoryAspect : IAspect
{
    InventorySnapshot Inventory { get; }

    bool TryReadItem(int slot, out SlotSnapshot item);
}
