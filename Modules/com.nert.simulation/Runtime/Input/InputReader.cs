using System;
using Nert.Foundation;

namespace Nert.Simulation;

public struct InputReader
{
    private readonly byte[] _buffer;
    private readonly int _end;
    private int _position;

    internal InputReader(byte[] buffer, int start, int end)
    {
        _buffer = buffer;
        _position = start;
        _end = end;
    }

    public bool AtEnd => _position >= _end;

    internal int Position
    {
        get => _position;
        set => _position = value;
    }

    public ulong ReadUnsigned()
    {
        ulong result = 0;
        var shift = 0;
        while (true)
        {
            if (_position >= _end)
            {
                throw new InvalidOperationException("Input log is truncated");
            }

            var value = _buffer[_position++];
            result |= (ulong)(value & 0x7F) << shift;
            if ((value & 0x80) == 0)
            {
                return result;
            }

            shift += 7;
            if (shift > 63)
            {
                throw new InvalidOperationException("Input log has a malformed number");
            }
        }
    }

    public long ReadLong()
    {
        var zigzag = ReadUnsigned();
        return (long)(zigzag >> 1) ^ -(long)(zigzag & 1);
    }

    public int ReadInt()
    {
        var value = ReadLong();
        if (value < int.MinValue || value > int.MaxValue)
        {
            throw new InvalidOperationException("Input log has a malformed number");
        }

        return (int)value;
    }

    public bool ReadBool() => ReadUnsigned() != 0;

    public SubjectId ReadSubject()
    {
        var index = ReadInt();
        var generation = ReadInt();
        return new SubjectId(index, generation);
    }

    internal byte ReadByte()
    {
        if (_position >= _end)
        {
            throw new InvalidOperationException("Input log is truncated");
        }

        return _buffer[_position++];
    }
}
