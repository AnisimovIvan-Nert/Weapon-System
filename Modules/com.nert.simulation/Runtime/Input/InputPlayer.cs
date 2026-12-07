using System;

namespace Nert.Simulation;

public sealed class InputPlayer
{
    private readonly InputCodecs _codecs;
    private InputReader _reader;
    private long _nextTick;
    private bool _hasNext;

    public InputPlayer(InputLog log, InputCodecs codecs)
    {
        _codecs = codecs;
        _reader = log.CreateReader();
        LastTick = log.LastTick;
        Advance();
    }

    public long LastTick { get; }
    public bool Finished => !_hasNext;

    public void ScheduleTick(World world)
    {
        var tick = world.Time.Tick + 1;
        if (_hasNext && _nextTick < tick)
        {
            throw new InvalidOperationException($"Input for tick {_nextTick} was missed at tick {tick}");
        }

        while (_hasNext && _nextTick == tick)
        {
            var id = _reader.ReadInt();
            var length = _reader.ReadInt();
            var end = _reader.Position + length;
            var entry = _codecs.Find(id);
            entry.Schedule(ref _reader, world);
            if (_reader.Position != end)
            {
                throw new InvalidOperationException($"Input codec {id} read {_reader.Position - end + length} of {length} bytes");
            }

            Advance();
        }
    }

    public void Step(World world)
    {
        ScheduleTick(world);
        world.Step();
    }

    private void Advance()
    {
        _hasNext = !_reader.AtEnd;
        if (_hasNext) _nextTick = _reader.ReadLong();
    }
}
