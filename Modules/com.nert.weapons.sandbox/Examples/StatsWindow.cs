using System.Globalization;
using Nert.Foundation;
using Nert.Presentation;
using Nert.Unity;
using UnityEngine.UIElements;

namespace Nert.Weapons.Sandbox;

public sealed class StatsWindow : AspectWindow<IStatsAspect>
{
    private readonly int _ticksPerSecond;
    private readonly Label _reload = new();
    private readonly Label _noise = new();

    public StatsWindow(ModelRegistry registry, SubjectId weapon, int ticksPerSecond) : base(registry, weapon, "Stats")
    {
        _ticksPerSecond = ticksPerSecond;
        _reload.AddToClassList("stats__line");
        Body.Add(_reload);
        _noise.AddToClassList("stats__line");
        Body.Add(_noise);
    }

    protected override void Bind(IStatsAspect model)
    {
        var reload = model.Observe(aspect => aspect.Stats.ReloadTicks, ShowReload);
        Track(reload);
        var noise = model.Observe(aspect => aspect.Stats.Suppressed, ShowNoise);
        Track(noise);
    }

    private void ShowReload(int ticks)
    {
        var seconds = (float)ticks / _ticksPerSecond;
        var text = seconds.ToString("0.00", CultureInfo.InvariantCulture);
        _reload.text = $"Reload: {text} s";
    }

    private void ShowNoise(bool suppressed)
    {
        _noise.text = suppressed ? "Shot: quiet" : "Shot: loud";
    }
}
