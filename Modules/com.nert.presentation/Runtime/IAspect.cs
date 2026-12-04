using System;
using Nert.Foundation;

namespace Nert.Presentation;

public interface IAspect
{
    SubjectId Subject { get; }
    int Version { get; }

    IDisposable On<TEvent>(Action<TEvent> handler)
        where TEvent : struct, ISubjectEvent;
}
