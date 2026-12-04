using Nert.Foundation;
using Nert.Presentation;
using Nert.Simulation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class EffectsLogWindow : AspectWindow<IWeaponModel>
{
    private const int MaxEntries = 10;

    private readonly ScrollView _entries = new();
    private readonly WeaponCatalog _catalog;

    public EffectsLogWindow(ModelRegistry registry, SubjectId weapon, WeaponCatalog catalog) : base(registry, weapon, "Effects")
    {
        _catalog = catalog;
        _entries.AddToClassList("effects__list");
        Body.Add(_entries);
        _entries.contentContainer.RegisterCallback<GeometryChangedEvent>(ScrollToEnd);
    }

    protected override void Bind(IWeaponModel model)
    {
        var shots = model.On<ShotFiredEvent>(shot => Write($"{(shot.Suppressed ? "Pew" : "Bang")}, {shot.RoundsLeft} left"));
        Track(shots);
        var dryFires = model.On<DryFiredEvent>(_ => Write("Click"));
        Track(dryFires);
        var reloadStarts = model.On<ReloadStartedEvent>(_ => Write("Reload started"));
        Track(reloadStarts);
        var ejections = model.On<MagazineEjectedEvent>(ejected => Write($"Ejected {ejected.Rounds}"));
        Track(ejections);
        var insertions = model.On<MagazineInsertedEvent>(inserted => Write($"Loaded {inserted.Rounds}"));
        Track(insertions);
        var attachments = model.On<ModAttachedEvent>(attached => Write($"Attached {_catalog.NameOf(attached.Content)}"));
        Track(attachments);
        var detachments = model.On<ModDetachedEvent>(detached => Write($"Detached {_catalog.NameOf(detached.Content)}"));
        Track(detachments);
        var refusals = model.On<OperationRejectedEvent>(rejected => Write($"Refused: {RefusalNames.Of(rejected.Reason)}"));
        Track(refusals);
    }

    private void Write(string text)
    {
        if (_entries.childCount == MaxEntries) _entries.RemoveAt(0);

        var entry = new Label(text);
        entry.AddToClassList("effects__entry");
        _entries.Add(entry);
    }

    private void ScrollToEnd(GeometryChangedEvent changed)
    {
        var scroller = _entries.verticalScroller;
        scroller.value = scroller.highValue;
    }
}
