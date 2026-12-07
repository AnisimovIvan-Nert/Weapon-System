using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation.Tests;

internal record struct Health(int Value);

internal readonly record struct HealthChangedEvent(SubjectId Target, int Value) : ISubjectEvent;

internal static class TestReasons
{
    public const int InvalidHealth = 1;
    public const int NoHealth = 2;
    public const int Frozen = 3;
}

internal readonly record struct Frozen();

internal enum Outcome
{
    Succeed,
    Fail,
    Throw
}

internal struct SpawnOperation(int health) : IOperation
{
    public SubjectId Subject { get; private set; }

    public Verdict Validate(WorldContext world)
        => health > 0 ? Verdict.Accept : Verdict.Reject(default, TestReasons.InvalidHealth);

    public bool Execute(WorldContext world)
    {
        Subject = world.Subjects.Create();
        var component = new Health(health);
        world.Components<Health>().Add(Subject, in component);
        return true;
    }
}

internal readonly struct DamageOperation(SubjectId target, int amount, Outcome outcome = Outcome.Succeed) : IOperation
{
    public SubjectId Target => target;
    public int Amount => amount;

    public Verdict Validate(WorldContext world)
        => world.Components<Health>().Has(target) ? Verdict.Accept : Verdict.Reject(target, TestReasons.NoHealth);

    public bool Execute(WorldContext world)
    {
        ref var health = ref world.Components<Health>().Write(target);
        health.Value -= amount;
        world.Events.Enqueue(new HealthChangedEvent(target, health.Value));

        if (outcome == Outcome.Throw)
        {
            throw new InvalidOperationException("Damage failed");
        }

        return outcome == Outcome.Succeed;
    }
}

internal readonly struct ReshapeOperation(SubjectId written, SubjectId removed, SubjectId destroyed, Outcome outcome) : IOperation
{
    public Verdict Validate(WorldContext world) => Verdict.Accept;

    public bool Execute(WorldContext world)
    {
        var healths = world.Components<Health>();
        var created = world.Subjects.Create();
        var component = new Health(99);
        healths.Add(created, in component);
        healths.Write(written).Value = 0;
        healths.Remove(removed);
        world.Subjects.Destroy(destroyed);
        world.Events.Enqueue(new HealthChangedEvent(written, 0));

        if (outcome == Outcome.Throw)
        {
            throw new InvalidOperationException("Reshape failed");
        }

        return outcome == Outcome.Succeed;
    }
}

internal readonly struct DoubleDamageOperation(SubjectId target, int amount, Outcome secondOutcome) : IOperation
{
    public Verdict Validate(WorldContext world)
        => world.Components<Health>().Has(target) ? Verdict.Accept : Verdict.Reject(target, TestReasons.NoHealth);

    public bool Execute(WorldContext world)
    {
        var first = new DamageOperation(target, amount);
        world.Execute(ref first);
        var second = new DamageOperation(target, amount, secondOutcome);
        world.Execute(ref second);
        return true;
    }
}

internal readonly struct DeferDamageOperation(SubjectId target, int amount) : IOperation
{
    public Verdict Validate(WorldContext world) => Verdict.Accept;

    public bool Execute(WorldContext world)
    {
        world.Schedule(new DamageOperation(target, amount));
        return true;
    }
}

internal readonly struct FreezeOperation(SubjectId target) : IOperation
{
    public Verdict Validate(WorldContext world) => Verdict.Accept;

    public bool Execute(WorldContext world)
    {
        var frozen = new Frozen();
        world.Components<Frozen>().Add(target, in frozen);
        return true;
    }
}

internal readonly struct ChainDamageOperation(SubjectId first, SubjectId second, int amount) : IOperation
{
    public Verdict Validate(WorldContext world) => Verdict.Accept;

    public bool Execute(WorldContext world)
    {
        var firstDamage = new DamageOperation(first, amount);
        var firstVerdict = world.Execute(ref firstDamage);
        if (!firstVerdict.IsAccepted)
        {
            return false;
        }

        var secondDamage = new DamageOperation(second, amount);
        var secondVerdict = world.Execute(ref secondDamage);
        return secondVerdict.IsAccepted;
    }
}

internal sealed class FrozenRule : IRule<DamageOperation>
{
    public int Checks { get; private set; }

    public Verdict Check(WorldContext world, in DamageOperation operation)
    {
        Checks++;
        var frozen = world.Components<Frozen>().Has(operation.Target);
        return frozen ? Verdict.Reject(operation.Target, TestReasons.Frozen) : Verdict.Accept;
    }
}

internal sealed class CountingValidation : IRule<DamageOperation>
{
    public int Checks { get; private set; }

    public Verdict Check(WorldContext world, in DamageOperation operation)
    {
        Checks++;
        return Verdict.Accept;
    }
}

internal sealed class DamageCodec : IOperationCodec<DamageOperation>
{
    public void Write(ref InputWriter writer, in DamageOperation operation)
    {
        writer.WriteSubject(operation.Target);
        writer.WriteInt(operation.Amount);
    }

    public DamageOperation Read(ref InputReader reader)
    {
        var target = reader.ReadSubject();
        var amount = reader.ReadInt();
        return new DamageOperation(target, amount);
    }
}

internal sealed class EchoSystem : ISystem
{
    public SubjectId Target { get; set; }

    public void Update(WorldContext world)
    {
        if (world.Time.Tick % 2 == 0) world.Schedule(new DamageOperation(Target, 1));
    }
}

internal sealed class AnnouncingSystem : ISystem
{
    public SubjectId Target { get; set; }

    public void Update(WorldContext world)
    {
        world.Events.Enqueue(new HealthChangedEvent(Target, 0));
    }
}

internal sealed class TickRecorder : ISystem
{
    public List<string> Log { get; } = [];
    public SubjectId Watched { get; set; }

    public void Update(WorldContext world)
    {
        var health = world.Components<Health>().Read(Watched);
        Log.Add($"tick {world.Time.Tick} health {health.Value}");
    }
}

internal sealed class RegenerationSystem : ISystem
{
    public void Update(WorldContext world)
    {
        var healths = world.Components<Health>();
        for (var i = healths.Count - 1; i >= 0; i--)
        {
            var subject = healths.SubjectAt(i);
            var heal = new DamageOperation(subject, -1);
            world.Execute(ref heal);
        }
    }
}
