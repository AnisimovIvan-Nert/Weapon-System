using System;
using Nert.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class SandboxInterface : IDisposable
{
    private const string ThemeResource = "NertSandboxTheme";

    private readonly ISandboxActions _actions;
    private readonly InputSession _session;
    private readonly PanelSettings _panelSettings;
    private readonly VisualElement _root;
    private VisualElement _windows;
    private ModelRegistry _models;
    private Label _modelCount;
    private Button _record;
    private Button _stop;
    private Button _replay;
    private Label _status;
    private int _shownModelCount;
    private bool _sessionShown;
    private InputSessionState _shownState;
    private long _shownTick;

    public SandboxInterface(Transform parent, ISandboxActions actions, InputSession session)
    {
        _actions = actions;
        _session = session;
        _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        var theme = Resources.Load<ThemeStyleSheet>(ThemeResource);
        _panelSettings.themeStyleSheet = theme;
        _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        _panelSettings.referenceResolution = new Vector2Int(1280, 720);

        var documentObject = new GameObject("Interface");
        documentObject.SetActive(false);
        documentObject.transform.SetParent(parent, false);
        var document = documentObject.AddComponent<UIDocument>();
        document.panelSettings = _panelSettings;
        documentObject.SetActive(true);

        _root = document.rootVisualElement;
        _root.AddToClassList("sandbox");
    }

    public void Build(ModelRegistry models, SandboxWeapon weapon, WeaponCatalog catalog, int ticksPerSecond)
    {
        _models = models;
        _root.Clear();
        var controls = AddRow("sandbox__controls");
        var toggles = AddRow("sandbox__controls");
        var session = AddRow("sandbox__controls");
        _windows = AddRow("sandbox__windows");

        controls.Add(new Button(_actions.Fire) { text = "Fire" });
        controls.Add(new Button(_actions.StartReload) { text = "Reload" });
        for (var i = 0; i < weapon.Mods.Count; i++)
        {
            var mod = weapon.Mods[i];
            var content = weapon.ContentOf(mod);
            controls.Add(new Button(() => _actions.ToggleMod(mod)) { text = catalog.NameOf(content) });
        }

        AddWindow(toggles, "HUD", new AmmoHudWindow(models, weapon.Pistol));
        AddWindow(toggles, "Inventory", new InventoryWindow(models, weapon.Inventory, catalog));
        AddWindow(toggles, "Effects", new EffectsLogWindow(models, weapon.Pistol, catalog));
        AddWindow(toggles, "Mods", new ModsWindow(models, weapon.Pistol, catalog));
        AddWindow(toggles, "Stats", new StatsWindow(models, weapon.Pistol, ticksPerSecond));

        _modelCount = new Label();
        _modelCount.AddToClassList("sandbox__models");
        controls.Add(_modelCount);
        _shownModelCount = -1;

        _record = new Button(_actions.Record) { text = "Record" };
        session.Add(_record);
        _stop = new Button(_actions.Stop) { text = "Stop" };
        session.Add(_stop);
        _replay = new Button(_actions.Replay) { text = "Replay" };
        session.Add(_replay);
        _status = new Label();
        _status.AddToClassList("sandbox__session");
        session.Add(_status);
        _sessionShown = false;
    }

    public void Refresh(long tick)
    {
        ShowModelCount();
        ShowSession(tick);
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(_panelSettings);
    }

    private VisualElement AddRow(string className)
    {
        var row = new VisualElement();
        row.AddToClassList(className);
        _root.Add(row);
        return row;
    }

    private void AddWindow(VisualElement toggles, string label, VisualElement window)
    {
        var slot = new VisualElement();
        slot.AddToClassList("sandbox__slot");
        slot.Add(window);
        _windows.Add(slot);

        var toggle = new Toggle(label) { value = true };
        toggle.RegisterValueChangedCallback(changed =>
        {
            if (changed.newValue) slot.Add(window);
            else window.RemoveFromHierarchy();
        });
        toggles.Add(toggle);
    }

    private void ShowModelCount()
    {
        if (_shownModelCount == _models.Count)
        {
            return;
        }

        _shownModelCount = _models.Count;
        _modelCount.text = $"Models: {_shownModelCount}";
    }

    private void ShowSession(long tick)
    {
        var state = _session.State;
        var ticking = state is InputSessionState.Recording or InputSessionState.Replaying;
        if (_sessionShown && state == _shownState && (!ticking || tick == _shownTick))
        {
            return;
        }

        _sessionShown = true;
        _shownState = state;
        _shownTick = tick;
        _status.text = Describe(state, tick);
        _record.SetEnabled(!_session.IsReplaying);
        _stop.SetEnabled(_session.IsRecording);
        _replay.SetEnabled(!_session.IsRecording && !_session.IsReplaying && _session.HasRecording);
    }

    private string Describe(InputSessionState state, long tick) => state switch
    {
        InputSessionState.Recording => $"Recording {tick} ticks",
        InputSessionState.Recorded => $"Recorded {_session.EndTick} ticks",
        InputSessionState.Replaying => $"Replaying {tick} / {_session.EndTick}",
        InputSessionState.Matched => "Replay matches",
        InputSessionState.Diverged => "Replay diverged",
        _ => string.Empty,
    };
}
