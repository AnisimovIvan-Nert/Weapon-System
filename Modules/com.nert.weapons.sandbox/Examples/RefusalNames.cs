using Nert.Simulation;

namespace Nert.Weapons.Sandbox;

public static class RefusalNames
{
    public static string Of(int reason)
    {
        if (reason == Verdict.ExecutionFailedReason)
        {
            return "Action failed";
        }

        var refusal = Refusals.ReasonOf(reason);
        return refusal switch
        {
            WeaponRefusal.Reloading => "Reloading",
            WeaponRefusal.NotFirearm => "No weapon",
            WeaponRefusal.NoFullerMagazine => "No fuller magazine",
            WeaponRefusal.InventoryFull => "Inventory full",
            WeaponRefusal.SlotOccupied => "Slot occupied",
            WeaponRefusal.SlotEmpty => "Nothing to remove",
            WeaponRefusal.ItemUnavailable => "Item unavailable",
            WeaponRefusal.NotReloading => "Not reloading",
            _ => "Not allowed"
        };
    }
}
