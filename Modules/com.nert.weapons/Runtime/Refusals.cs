using Nert.Foundation;
using Nert.Simulation;

namespace Nert.Weapons;

public static class Refusals
{
    public static Verdict Reject(SubjectId target, WeaponRefusal reason) => Verdict.Reject(target, (int)reason);

    public static Verdict Require(bool condition, SubjectId target, WeaponRefusal reason) =>
        condition ? Verdict.Accept : Reject(target, reason);

    public static WeaponRefusal ReasonOf(int reason) =>
        reason > 0 && reason <= (int)WeaponRefusal.NotReloading ? (WeaponRefusal)reason : WeaponRefusal.None;
}
