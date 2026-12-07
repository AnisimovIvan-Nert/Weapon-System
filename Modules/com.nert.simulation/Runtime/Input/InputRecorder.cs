namespace Nert.Simulation;

public sealed class InputRecorder : IScheduleListener
{
    private readonly InputCodecs _codecs;
    private InputWriter _writer;
    private InputWriter _payload = new(64);

    public InputRecorder(InputCodecs codecs, int capacity = 256)
    {
        _codecs = codecs;
        _writer = new InputWriter(capacity);
        InputLog.WriteHeader(ref _writer);
    }

    public int Count { get; private set; }

    public void Scheduled<TOperation>(long tick, in TOperation operation)
        where TOperation : struct, IOperation
    {
        var entry = _codecs.Find<TOperation>();
        _payload.Clear();
        entry.Write(ref _payload, in operation);
        _writer.WriteLong(tick);
        _writer.WriteInt(entry.Id);
        _writer.WriteInt(_payload.Length);
        _writer.WriteFrom(in _payload);
        Count++;
    }

    public InputLog ToLog()
    {
        var bytes = _writer.ToArray();
        return InputLog.FromBytes(bytes);
    }
}
