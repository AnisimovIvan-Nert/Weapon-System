using System;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class World
{
    private readonly Transaction _transaction = new();
    private readonly SubjectPool _pool;
    private readonly ComponentRegistry _components;
    private OperationQueue _scheduled = new();
    private OperationQueue _running = new();
    private Verdict _nestedRefusal;
    private bool _stepping;

    public World(EventQueue events, int ticksPerSecond = 60)
    {
        Events = events;
        Time = new WorldClock(ticksPerSecond);
        _pool = new SubjectPool(_transaction);
        _components = new ComponentRegistry(_transaction);
        Subjects = new Subjects(_pool, _components, events, _transaction);
        Context = new WorldContext(this);
    }

    public EventQueue Events { get; }
    public WorldClock Time { get; }
    public Subjects Subjects { get; }
    public RuleBook Rules { get; } = new();
    public SystemList Systems { get; } = new();
    public WorldContext Context { get; }
    public IScheduleListener ScheduleListener { get; set; }

    public ComponentStore<TComponent> Components<TComponent>()
        where TComponent : struct
        => _components.Get<TComponent>();

    public void Schedule<TOperation>(in TOperation operation)
        where TOperation : struct, IOperation
    {
        if (!_stepping) ScheduleListener?.Scheduled(Time.Tick + 1, in operation);
        _scheduled.Add(in operation);
    }

    public Verdict Execute<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var verdict = Check(ref operation);
        if (!verdict.IsAccepted)
        {
            if (_transaction.Active) _nestedRefusal = verdict;
            return verdict;
        }

        var outermost = !_transaction.Active;
        if (outermost)
        {
            _transaction.Begin();
            _nestedRefusal = Verdict.Accept;
        }

        bool executed;
        try
        {
            executed = operation.Execute(Context);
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
        return _nestedRefusal.IsAccepted ? Verdict.ExecutionFailed : _nestedRefusal;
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
            Time.Advance();
            (_running, _scheduled) = (_scheduled, _running);
            _running.Run(this);
            Systems.Update(Context);
            if (Events.StagedCount > 0) Events.Commit();
        }
        finally
        {
            _stepping = false;
        }
    }

    public ulong Digest()
    {
        var hash = StableHash.Mix(StableHash.Seed, Time.Tick);
        hash = _pool.Digest(hash);
        var components = _components.Digest();
        return StableHash.Mix(hash, components);
    }

    internal void ExecuteScheduled<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var verdict = Execute(ref operation);
        if (verdict.IsAccepted)
        {
            return;
        }

        Events.Enqueue(new OperationRejectedEvent(verdict.Target, verdict.Reason));
        Events.Commit();
    }

    private Verdict Check<TOperation>(ref TOperation operation)
        where TOperation : struct, IOperation
    {
        var verdict = Rules.Check(Context, in operation);
        return verdict.IsAccepted ? operation.Validate(Context) : verdict;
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
