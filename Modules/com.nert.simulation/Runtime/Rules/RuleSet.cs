using System;

namespace Nert.Simulation;

internal abstract class RuleSet
{
}

internal sealed class RuleSet<TOperation> : RuleSet
    where TOperation : struct, IOperation
{
    private IRule<TOperation>[] _rules = [];

    public void Add(IRule<TOperation> rule)
    {
        var rules = new IRule<TOperation>[_rules.Length + 1];
        Array.Copy(_rules, rules, _rules.Length);
        rules[^1] = rule;
        _rules = rules;
    }

    public Verdict Check(WorldContext world, in TOperation operation)
    {
        var rules = _rules;
        for (var i = 0; i < rules.Length; i++)
        {
            var verdict = rules[i].Check(world, in operation);
            if (!verdict.IsAccepted)
            {
                return verdict;
            }
        }

        return Verdict.Accept;
    }
}
