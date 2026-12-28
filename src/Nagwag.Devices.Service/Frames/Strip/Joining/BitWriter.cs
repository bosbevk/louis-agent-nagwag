using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Devices.Service.Frames.Strip.Joining;

/// <summary>Writes a picture's bytes and then its coded data bit by bit, never past the room it was given.</summary>
internal sealed class BitWriter(int room)
{
    private readonly byte[] _bytes = new byte[room];
    private int _length;
    private ulong _bits;
    private int _count;

    /// <summary>Writes whole bytes as they are, before any bits.</summary>
    public void Copy(ReadOnlySpan<byte> bytes)
    {
        UnknownPhotoException.ThrowUnless(bytes.Length <= _bytes.Length - _length);
        bytes.CopyTo(_bytes.AsSpan(_length));
        _length += bytes.Length;
    }

    /// <summary>Writes the low bits of a value, which has none above them.</summary>
    public void Put(uint value, int count)
    {
        _bits = (_bits << count) | value;
        _count += count;
        while (_count >= 8)
        {
            _count -= 8;
            var one = (byte)(_bits >> _count);
            Add(one);

            // A nought after an FF says it is data and not a marker.
            if (one == 0xFF)
                Add(0);
        }
    }

    /// <summary>Fills the last byte with ones, writes the end mark and gives the finished bytes.</summary>
    public byte[] End()
    {
        var spare = (8 - _count) % 8;
        Put((1u << spare) - 1, spare);
        Add(0xFF);
        Add(0xD9);
        return _bytes[.._length];
    }

    /// <summary>Writes one byte, if there is room.</summary>
    private void Add(byte one)
    {
        UnknownPhotoException.ThrowUnless(_length < _bytes.Length);
        _bytes[_length++] = one;
    }
}
