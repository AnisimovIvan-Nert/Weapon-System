using Nert.Simulation;

namespace Nert.Weapons.Sandbox;

public sealed class InputSession
{
    private readonly InputCodecs _codecs = new();
    private InputRecorder _recorder;
    private InputPlayer _player;
    private InputLog _log;
    private ulong _endDigest;

    public InputSession()
    {
        WeaponInputCodecs.Register(_codecs);
    }

    public InputSessionState State { get; private set; }
    public long EndTick { get; private set; }
    public bool IsRecording => State == InputSessionState.Recording;
    public bool IsReplaying => State == InputSessionState.Replaying;
    public bool HasRecording => _log != null;

    public void StartRecording(World world)
    {
        _recorder = new InputRecorder(_codecs);
        world.ScheduleListener = _recorder;
        State = InputSessionState.Recording;
    }

    public void StopRecording(World world)
    {
        _log = _recorder.ToLog();
        EndTick = world.Time.Tick;
        _endDigest = world.Digest();
        world.ScheduleListener = null;
        _recorder = null;
        State = InputSessionState.Recorded;
    }

    public void StartReplay(World world)
    {
        _player = new InputPlayer(_log, _codecs);
        State = InputSessionState.Replaying;
        FinishAtEnd(world);
    }

    public void BeforeStep(World world)
    {
        if (IsReplaying) _player.ScheduleTick(world);
    }

    public void AfterStep(World world)
    {
        if (IsReplaying) FinishAtEnd(world);
    }

    private void FinishAtEnd(World world)
    {
        if (world.Time.Tick < EndTick)
        {
            return;
        }

        var digest = world.Digest();
        _player = null;
        State = digest == _endDigest ? InputSessionState.Matched : InputSessionState.Diverged;
    }
}
