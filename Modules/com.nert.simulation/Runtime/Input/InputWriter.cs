using System;
using Nert.Foundation;

namespace Nert.Simulation;

public struct InputWriter
{
    private byte[] _buffer;
    private int _length;

    public InputWriter(int capacity)
    {
        _buffer = new byte[Math.Max(capacity, 16)];
        _length = 0;
    }

    public int Length => _length;

    public void WriteUnsigned(ulong value)
    {
        while (value >= 0x80)
        {
            Append((byte)(value | 0x80));
            value >>= 7;
        }

        Append((byte)value);
    }

    public void WriteLong(long value)
    {
        var zigzag = (ulong)((value << 1) ^ (value >> 63));
        WriteUnsigned(zigzag);
    }

    public void WriteInt(int value) => WriteLong(value);

    public void WriteBool(bool value) => Append(value ? (byte)1 : (byte)0);

    public void WriteSubject(SubjectId subject)
    {
        WriteInt(subject.Index);
        WriteInt(subject.Generation);
    }

    public byte[] ToArray()
    {
        var bytes = new byte[_length];
        if (_length > 0) Array.Copy(_buffer, bytes, _length);

        return bytes;
    }

    internal void Clear()
    {
        _length = 0;
    }

    internal void WriteRaw(byte[] bytes)
    {
        Reserve(bytes.Length);
        Array.Copy(bytes, 0, _buffer, _length, bytes.Length);
        _length += bytes.Length;
    }

    internal void WriteFrom(in InputWriter other)
    {
        if (other._length == 0)
        {
            return;
        }

        Reserve(other._length);
        Array.Copy(other._buffer, 0, _buffer, _length, other._length);
        _length += other._length;
    }

    private void Append(byte value)
    {
        Reserve(1);
        _buffer[_length++] = value;
    }

    private void Reserve(int extra)
    {
        var capacity = _buffer == null ? 0 : _buffer.Length;
        if (_length + extra <= capacity)
        {
            return;
        }

        var next = Math.Max(Math.Max(capacity * 2, 16), _length + extra);
        Array.Resize(ref _buffer, next);
    }
}
