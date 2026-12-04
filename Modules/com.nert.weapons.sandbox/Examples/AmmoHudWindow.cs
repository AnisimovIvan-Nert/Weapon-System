using Nert.Foundation;
using Nert.Presentation;
using Nert.Simulation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class AmmoHudWindow : AspectWindow<IAmmoAspect>
{
    private const long RefusalMilliseconds = 1000;

    private readonly Label _rounds = new();
    private readonly Label _status = new();
    private readonly IVisualElementScheduledItem _clearRefusal;
    private bool _reloading;
    private string _refusal = string.Empty;

    public AmmoHudWindow(ModelRegistry registry, SubjectId weapon) : base(registry, weapon, "HUD")
    {
        _rounds.AddToClassList("hud__rounds");
        Body.Add(_rounds);
        _status.AddToClassList("hud__status");
        Body.Add(_status);
        _clearRefusal = schedule.Execute(ClearRefusal);
        _clearRefusal.Pause();
    }

    protected override void Bind(IAmmoAspect model)
    {
        var rounds = model.Observe(aspect => (aspect.Ammo.Rounds, aspect.Ammo.Capacity), ShowRounds);
        Track(rounds);
        var status = model.Observe(aspect => aspect.Ammo.Reloading, ShowReloading);
        Track(status);
        var refusals = model.On<OperationRejectedEvent>(ShowRefusal);
        Track(refusals);
    }

    private void ShowRounds((int Rounds, int Capacity) ammo)
    {
        _rounds.text = $"{ammo.Rounds} / {ammo.Capacity}";
    }

    private void ShowReloading(bool reloading)
    {
        _reloading = reloading;
        ShowStatus();
    }

    private void ShowRefusal(OperationRejectedEvent rejected)
    {
        _refusal = RefusalNames.Of(rejected.Reason);
        ShowStatus();
        _clearRefusal.ExecuteLater(RefusalMilliseconds);
    }

    private void ClearRefusal()
    {
        _refusal = string.Empty;
        ShowStatus();
    }

    private void ShowStatus()
    {
        _status.text = _reloading ? "Reloading" : _refusal;
        _status.EnableInClassList("hud__status--refusal", !_reloading && _refusal.Length > 0);
    }
}
