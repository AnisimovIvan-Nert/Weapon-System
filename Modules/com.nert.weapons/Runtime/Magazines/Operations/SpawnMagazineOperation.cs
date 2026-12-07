using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public struct SpawnMagazineOperation(int capacity, int rounds) : IOperation
{
    public SubjectId Magazine { get; private set; }

    public Verdict Validate(WorldContext world)
        => Refusals.Require(capacity > 0 && rounds >= 0 && rounds <= capacity, default, WeaponRefusal.InvalidArgument);

    public bool Execute(WorldContext world)
    {
        Magazine = world.Subjects.Create();
        var magazine = new Magazine(rounds, capacity);
        world.Components<Magazine>().Add(Magazine, in magazine);
        return true;
    }
}
