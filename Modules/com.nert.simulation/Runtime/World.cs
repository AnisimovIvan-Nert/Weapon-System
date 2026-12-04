using System;
using System.Collections.Generic;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class World
{
    private const int InitialStoreCapacity = 16;

    private readonly Transaction _transaction = new();
    private readonly SubjectPool _subjects;
    private readonly OperationQueue _scheduled = new();
    private readonly List<ISystem> _systems = [];
    private IComponentStore[] _stores = new IComponentStore[InitialStoreCapacity];
    private RuleSet[] _ruleSets = new RuleSet[InitialStoreCapacity];
    private bool _stepping;

    public World(EventQueue events, int ticksPerSecond = 60)
    {
        if (ticksPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        }

        Events = events;
        TicksPerSecond = ticksPerSecond;
        _subjects = new SubjectPool(_transaction);
    }

    public EventQueue Events { get; }
    public int TicksPerSecond { get; }
    public long Tick { get; private set; }
    public int Count => _subjects.Count;
    public IScheduleListener ScheduleListener { get; set; }

    public int MillisecondsToTicks(int milliseconds) => (int)(((long)milliseconds * TicksPerSecond + 500) / 1000);

    public SubjectId Create()
    {
        var subject = _subjects.Create();
        Events.Enqueue(new SubjectCreatedEvent(subject));
        return subject;
    }

    public bool IsAlive(SubjectId subject) => _subjects.IsAlive(subject);

    public void Destroy(SubjectId subject)
    {
        if (!IsAlive(subject))
        {
            throw new InvalidOperationException($"Subject {subject} is not alive");
        }

        var stores = _stores;
        for (var i = 0; i < stores.Length; i++)
        {
            stores[i]?.Remove(subject);
        }

        _subjects.Destroy(subject);
        Events.Enqueue(new SubjectDestroyedEvent(subject));
    }

    public ComponentStore<T> Components<T>()
        where T : struct
    {
        var id = TypeIndex<IComponentStore, T>.Value;
        if (id >= _stores.Length)
        {
            var capacity = Math.Max(id + 1, _stores.Length * 2);
            Array.Resize(ref _stores, capacity);
        }

        if (_stores[id] is ComponentStore<T> existing) return existing;

        var store = new ComponentStore<T>(_transaction);
        _stores[id] = store;
        return store;
    }

    public void AddSystem(ISystem system)
    {
        _systems.Add(system);
    }

    public void AddRule<TOperation>(IRule<TOperation> rule)
        where TOperation : struct, IOperation
    {
        var id = TypeIndex<IOperation, TOperation>.Value;
        if (id >= _ruleSets.Length)
        {
            var capacity = Math.Max(id + 1, _ruleSets.Length * 2);
            Array.Resize(ref _ruleSets, capacity);
        }

        if (_ruleSets[id] is not RuleSet<TOperation> rules)
        {
            rules = new RuleSet<TOperation>();
            _ruleSets[id] = rules;
        }

        rules.Add(rule);
    }

    public void Schedule<TOperation>(in TOperation operation)
        where TOperation : struct, IOperation
    {
        _scheduled.Add(in operation);
        if (!_stepping) ScheduleListener?.Scheduled(Tick + 1, in operation);
    }

    public Verdict Execute<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var verdict = Check(ref operation);
        if (!verdict.Accepted)
        {
            return verdict;
        }

        var outermost = !_transaction.Active;
        if (outermost) _transaction.Begin();

        bool executed;
        try
        {
            executed = operation.Execute(this);
        }
        catch
        {
            if (outermost) Rollback();
            throw;
        }

        if (!outermost)
        {
            if (!executed)
            {
                throw new InvalidOperationException($"Nested operation {typeof(TOperation).Name} failed after validation");
            }

            return Verdict.Accept;
        }

        if (executed)
        {
            Commit();
            return Verdict.Accept;
        }

        Rollback();
        return Verdict.ExecutionFailed;
    }

    public ulong Digest()
    {
        var hash = StableHash.Mix(StableHash.Seed, Tick);
        hash = _subjects.Digest(hash);
        var stores = 0UL;
        for (var i = 0; i < _stores.Length; i++)
        {
            var store = _stores[i];
            if (store != null) stores += store.Digest();
        }

        return StableHash.Mix(hash, stores);
    }

    public void Step()
    {
        if (_stepping || _transaction.Active)
        {
            throw new InvalidOperationException("World is already stepping");
        }

        _stepping = true;
        try
        {
            Tick++;
            _scheduled.Run(this);

            for (var i = 0; i < _systems.Count; i++)
            {
                _systems[i].Update(this);
            }
        }
        finally
        {
            _stepping = false;
        }
    }

    internal void ExecuteScheduled<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var verdict = Execute(ref operation);
        if (verdict.Accepted)
        {
            return;
        }

        Events.Enqueue(new OperationRejectedEvent(verdict.Target, verdict.Reason));
        Events.Commit();
    }

    private Verdict Check<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var id = TypeIndex<IOperation, TOperation>.Value;
        if (id < _ruleSets.Length && _ruleSets[id] is RuleSet<TOperation> rules)
        {
            var verdict = rules.Check(this, in operation);
            if (!verdict.Accepted)
            {
                return verdict;
            }
        }

        return operation.Validate(this);
    }

    private void Commit()
    {
        _transaction.Commit();
        Events.Commit();
    }

    private void Rollback()
    {
        _transaction.Rollback();
        Events.Rollback();
    }
}
