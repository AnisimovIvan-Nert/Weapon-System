using Nert.Foundation;

namespace Nert.Weapons;

public readonly record struct ModAttachedEvent(SubjectId Target, SubjectId Mod, ModSlot Slot, ContentId Content) : ISubjectEvent;
