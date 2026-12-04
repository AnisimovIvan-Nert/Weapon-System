using System;

namespace Nert.Simulation;

public sealed class InputLog
{
    public const int FormatVersion = 1;

    private static readonly byte[] Magic = { (byte)'N', (byte)'R', (byte)'T', (byte)'I' };

    private readonly byte[] _bytes;
    private readonly int _start;

    private InputLog(byte[] bytes, int start, int count, long lastTick)
    {
        _bytes = bytes;
        _start = start;
        Count = count;
        LastTick = lastTick;
    }

    public int Count { get; }
    public long LastTick { get; }

    public byte[] ToBytes()
    {
        var bytes = new byte[_bytes.Length];
        Array.Copy(_bytes, bytes, _bytes.Length);
        return bytes;
    }

    public static InputLog FromBytes(byte[] bytes)
    {
        var copy = new byte[bytes.Length];
        Array.Copy(bytes, copy, bytes.Length);
        var reader = new InputReader(copy, 0, copy.Length);
        for (var i = 0; i < Magic.Length; i++)
        {
            var value = reader.ReadByte();
            if (value != Magic[i])
            {
                throw new InvalidOperationException("Not an input log");
            }
        }

        var version = reader.ReadInt();
        if (version != FormatVersion)
        {
            throw new InvalidOperationException($"Unsupported input log version {version}");
        }

        var start = reader.Position;
        var count = 0;
        var lastTick = 0L;
        while (!reader.AtEnd)
        {
            var tick = reader.ReadLong();
            if (tick < lastTick || tick <= 0)
            {
                throw new InvalidOperationException("Input log ticks are out of order");
            }

            reader.ReadInt();
            var length = reader.ReadInt();
            if (length < 0 || reader.Position + length > copy.Length)
            {
                throw new InvalidOperationException("Input log is truncated");
            }

            reader.Position += length;
            lastTick = tick;
            count++;
        }

        return new InputLog(copy, start, count, lastTick);
    }

    internal static void WriteHeader(ref InputWriter writer)
    {
        writer.WriteRaw(Magic);
        writer.WriteInt(FormatVersion);
    }

    internal InputReader CreateReader() => new(_bytes, _start, _bytes.Length);
}
