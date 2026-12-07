using System;
using Nert.Events;

namespace Nert.Presentation;

public sealed partial class ModelRegistry
{
    private readonly record struct Factory(Func<SubjectId, bool> Accepts, Func<SubjectId, Model> Create);
}
