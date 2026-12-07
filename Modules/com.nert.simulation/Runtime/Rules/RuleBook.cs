using System;
using Nert.Foundation;

namespace Nert.Simulation;

public sealed class RuleBook
{
    private const int InitialCapacity = 16;

    private RuleSet[] _ruleSets = new RuleSet[InitialCapacity];

    public void Add<TOperation>(IRule<TOperation> rule)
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

    internal Verdict Check<TOperation>(WorldContext world, in TOperation operation)
        where TOperation : struct, IOperation
    {
        var id = TypeIndex<IOperation, TOperation>.Value;
        return id < _ruleSets.Length && _ruleSets[id] is RuleSet<TOperation> rules
            ? rules.Check(world, in operation)
            : Verdict.Accept;
    }
}
