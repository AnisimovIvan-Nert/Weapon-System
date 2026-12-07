using System.Collections.Generic;
using Nert.Foundation;
using Nert.Simulation;
using Nert.Unity;
using Nert.Weapons.Authoring;
using UnityEngine;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class WeaponSandbox : SimulationHost
{
    private const string ThemeResource = "NertSandboxTheme";

    [SerializeField] private LoadoutAsset _loadout;

    private readonly InputCodecs _codecs = new();
    private readonly List<SubjectId> _mods = [];
    private WeaponCatalog _catalog;
    private LoadoutDefinition _definition;
    private WeaponCommands _commands;
    private WeaponReader _reader;
    private SubjectId _pistol;
    private SubjectId _inventory;
    private PanelSettings _panelSettings;
    private VisualElement _root;
    private VisualElement _windows;
    private Label _modelCount;
    private int _shownModelCount = -1;
    private Button _record;
    private Button _stop;
    private Button _replay;
    private Label _session;
    private long _shownTick = -1;
    private InputRecorder _recorder;
    private InputPlayer _player;
    private InputLog _log;
    private long _endTick;
    private ulong _endDigest;

    private bool Replaying => _player != null;

    protected override void Awake()
    {
        base.Awake();
        WeaponInputCodecs.Register(_codecs);
        _catalog = _loadout.CreateCatalog();
        _definition = _loadout.ToDefinition();
        CreateDocument();
        BuildSimulation();
        BuildInterface();
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        ShowModelCount();
        ShowSessionProgress();
    }

    protected override void OnBeforeStep()
    {
        if (Replaying) _player.ScheduleTick(World);
    }

    protected override void OnStepped()
    {
        if (Replaying) FinishReplayAtEnd();
    }

    private void OnDestroy()
    {
        Destroy(_panelSettings);
    }

    private void BuildSimulation()
    {
        World.Systems.Add(new ReloadSystem());
        WeaponRules.Register(World);
        _commands = new WeaponCommands(World);
        _reader = new WeaponReader(World);
        WeaponModels.Register(Models, _reader);
        var spawner = new WeaponSpawner(World);
        var loadout = spawner.SpawnLoadout(_catalog, _definition);
        _inventory = loadout.Inventory;
        _pistol = loadout.Firearm;
        _mods.Clear();
        CollectMods(loadout.Stored);
        CollectMods(loadout.Attached);
    }

    private void CollectMods(IReadOnlyList<SubjectId> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var kind = _reader.ReadKind(items[i]);
            if (kind == ItemKind.Mod) _mods.Add(items[i]);
        }
    }

    private void Rebuild()
    {
        Restart();
        BuildSimulation();
        BuildInterface();
    }

    private void CreateDocument()
    {
        _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        var theme = Resources.Load<ThemeStyleSheet>(ThemeResource);
        _panelSettings.themeStyleSheet = theme;
        _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        _panelSettings.referenceResolution = new Vector2Int(1280, 720);

        var documentObject = new GameObject("Interface");
        documentObject.SetActive(false);
        documentObject.transform.SetParent(transform, false);
        var document = documentObject.AddComponent<UIDocument>();
        document.panelSettings = _panelSettings;
        documentObject.SetActive(true);

        _root = document.rootVisualElement;
        _root.AddToClassList("sandbox");
    }

    private void BuildInterface()
    {
        _root.Clear();
        var controls = new VisualElement();
        controls.AddToClassList("sandbox__controls");
        _root.Add(controls);
        var toggles = new VisualElement();
        toggles.AddToClassList("sandbox__controls");
        _root.Add(toggles);
        var session = new VisualElement();
        session.AddToClassList("sandbox__controls");
        _root.Add(session);
        _windows = new VisualElement();
        _windows.AddToClassList("sandbox__windows");
        _root.Add(_windows);

        controls.Add(new Button(Fire) { text = "Fire" });
        controls.Add(new Button(StartReload) { text = "Reload" });
        for (var i = 0; i < _mods.Count; i++)
        {
            var mod = _mods[i];
            var content = _reader.ReadMod(mod).Content;
            controls.Add(new Button(() => ToggleMod(mod)) { text = _catalog.NameOf(content) });
        }

        AddWindow(toggles, "HUD", new AmmoHudWindow(Models, _pistol));
        AddWindow(toggles, "Inventory", new InventoryWindow(Models, _inventory, _catalog));
        AddWindow(toggles, "Effects", new EffectsLogWindow(Models, _pistol, _catalog));
        AddWindow(toggles, "Mods", new ModsWindow(Models, _pistol, _catalog));
        AddWindow(toggles, "Stats", new StatsWindow(Models, _pistol, World.Time.TicksPerSecond));

        _modelCount = new Label();
        _modelCount.AddToClassList("sandbox__models");
        controls.Add(_modelCount);
        _shownModelCount = -1;

        _record = new Button(Record) { text = "Record" };
        session.Add(_record);
        _stop = new Button(Stop) { text = "Stop" };
        session.Add(_stop);
        _replay = new Button(Replay) { text = "Replay" };
        session.Add(_replay);
        _session = new Label();
        _session.AddToClassList("sandbox__session");
        session.Add(_session);
        _shownTick = -1;
        RefreshSessionButtons();
    }

    private void AddWindow(VisualElement controls, string label, VisualElement window)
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
        controls.Add(toggle);
    }

    private void Record()
    {
        Rebuild();
        _recorder = new InputRecorder(_codecs);
        World.ScheduleListener = _recorder;
        RefreshSessionButtons();
    }

    private void Stop()
    {
        _log = _recorder.ToLog();
        _endTick = World.Time.Tick;
        _endDigest = World.Digest();
        World.ScheduleListener = null;
        _recorder = null;
        _session.text = $"Recorded {_endTick} ticks";
        RefreshSessionButtons();
    }

    private void Replay()
    {
        Rebuild();
        _player = new InputPlayer(_log, _codecs);
        RefreshSessionButtons();
        FinishReplayAtEnd();
    }

    private void FinishReplayAtEnd()
    {
        if (World.Time.Tick < _endTick)
        {
            return;
        }

        var digest = World.Digest();
        _player = null;
        _session.text = digest == _endDigest ? "Replay matches" : "Replay diverged";
        RefreshSessionButtons();
    }

    private void RefreshSessionButtons()
    {
        var recording = _recorder != null;
        _record.SetEnabled(!Replaying);
        _stop.SetEnabled(recording);
        _replay.SetEnabled(!recording && !Replaying && _log != null);
    }

    private void ShowModelCount()
    {
        if (_shownModelCount == Models.Count)
        {
            return;
        }

        _shownModelCount = Models.Count;
        _modelCount.text = $"Models: {_shownModelCount}";
    }

    private void ShowSessionProgress()
    {
        if (_shownTick == World.Time.Tick)
        {
            return;
        }

        _shownTick = World.Time.Tick;
        if (_recorder != null) _session.text = $"Recording {_shownTick} ticks";
        else if (Replaying) _session.text = $"Replaying {_shownTick} / {_endTick}";
    }

    private void Fire()
    {
        if (Replaying)
        {
            return;
        }

        _commands.Fire(_pistol);
    }

    private void StartReload()
    {
        if (Replaying)
        {
            return;
        }

        _commands.StartReload(_pistol);
    }

    private void ToggleMod(SubjectId mod)
    {
        if (Replaying)
        {
            return;
        }

        var slot = _reader.ReadMod(mod).Slot;
        var attached = _reader.ReadAttached(_pistol, slot);
        if (attached == mod) _commands.Detach(_pistol, slot);
        else _commands.Attach(_pistol, mod);
    }
}
