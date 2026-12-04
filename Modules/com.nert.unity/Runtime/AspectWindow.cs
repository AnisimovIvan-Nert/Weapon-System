using System;
using System.Collections.Generic;
using Nert.Foundation;
using Nert.Presentation;
using UnityEngine.UIElements;

namespace Nert.Unity;

public abstract class AspectWindow<TAspect> : VisualElement
    where TAspect : class, IAspect
{
    public const string UssClassName = "nert-window";
    public const string TitleUssClassName = UssClassName + "__title";
    public const string BodyUssClassName = UssClassName + "__body";

    private readonly ModelRegistry _registry;
    private readonly SubjectId _subject;
    private readonly List<IDisposable> _subscriptions = [];
    private Model.Handle<TAspect> _handle;

    protected VisualElement Body { get; }

    protected AspectWindow(ModelRegistry registry, SubjectId subject, string title)
    {
        _registry = registry;
        _subject = subject;

        AddToClassList(UssClassName);
        var titleLabel = new Label(title);
        titleLabel.AddToClassList(TitleUssClassName);
        Add(titleLabel);
        Body = new VisualElement();
        Body.AddToClassList(BodyUssClassName);
        Add(Body);

        RegisterCallback<AttachToPanelEvent>(OnAttached);
        RegisterCallback<DetachFromPanelEvent>(OnDetached);
    }

    protected abstract void Bind(TAspect model);

    protected void Track(IDisposable subscription)
    {
        _subscriptions.Add(subscription);
    }

    private void OnAttached(AttachToPanelEvent attached)
    {
        _handle = _registry.Acquire<TAspect>(_subject);
        Bind(_handle.Model);
    }

    private void OnDetached(DetachFromPanelEvent detached)
    {
        for (var i = 0; i < _subscriptions.Count; i++)
        {
            _subscriptions[i].Dispose();
        }

        _subscriptions.Clear();
        _handle.Dispose();
        _handle = null;
    }
}
