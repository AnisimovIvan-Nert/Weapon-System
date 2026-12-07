using System;
using Nert.Foundation;

namespace Nert.Simulation;

public readonly record struct Verdict(SubjectId Target, int Reason)
{
    public const int ExecutionFailedReason = -1;

    public bool IsAccepted => Reason == 0;

    public static Verdict Accept => default;
    public static Verdict ExecutionFailed => new(default, ExecutionFailedReason);

    public static Verdict Reject(SubjectId target, int reason)
    {
        return reason != 0
            ? new Verdict(target, reason)
            : throw new ArgumentOutOfRangeException(nameof(reason));
    }
}
