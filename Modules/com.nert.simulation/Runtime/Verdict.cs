using System;
using Nert.Foundation;

namespace Nert.Simulation;

public readonly record struct Verdict(SubjectId Target, int Reason)
{
    public const int ExecutionFailedReason = -1;

    public static Verdict Accept => default;
    public static Verdict ExecutionFailed => new(default, ExecutionFailedReason);

    public bool Accepted => Reason == 0;

    public static Verdict Reject(SubjectId target, int reason)
    {
        if (reason == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        return new Verdict(target, reason);
    }
}
