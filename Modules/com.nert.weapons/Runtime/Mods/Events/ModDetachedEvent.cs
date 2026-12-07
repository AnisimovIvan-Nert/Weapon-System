using Nert.Events;

namespace Nert.Weapons;

public readonly record struct ModDetachedEvent(SubjectId Target, SubjectId Mod, ModSlot Slot, ContentId Content) : ISubjectEvent;
