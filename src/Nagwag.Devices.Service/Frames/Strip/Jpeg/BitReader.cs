namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>Reads a picture's coded data bit by bit, and no further than a marker.</summary>
internal ref struct BitReader(ReadOnlySpan<byte> data)
{
    private const byte Marker = 0xFF;
    private const byte EndOfImage = 0xD9;

    private readonly ReadOnlySpan<byte> _data = data;
    private int _next;
    private ulong _bits;
    private int _count;

    /// <summary>The next bits, left where they are; past the data's end they read as ones.</summary>
    public int Peek(int count)
    {
        if (_count < count)
            Fill();

        var missing = Math.Max(count - _count, 0);
        var ones = (1UL << missing) - 1;
        var bits = missing == 0 ? _bits >> (_count - count) : (_bits << missing) | ones;
        return (int)(bits & ((1UL << count) - 1));
    }

    /// <summary>Passes over bits, which the data must still hold.</summary>
    public void Skip(int count)
    {
        if (_count < count)
            Fill();

        UnknownPhotoException.ThrowUnless(count <= _count);
        _count -= count;
    }

    /// <summary>Reads a value of this many bits, where a first bit of nought means below nought.</summary>
    public int TakeSigned(int size)
    {
        if (size == 0)
            return 0;

        var value = Peek(size);
        Skip(size);
        return value < 1 << (size - 1) ? value - (1 << size) + 1 : value;
    }

    /// <summary>
    /// Checks that only filling ones are left and then the end mark, as the data's last two bytes. Gives where the
    /// mark is and how many ones filled the last byte.
    /// </summary>
    public (int MarkerAt, int Unused) Finish()
    {
        Fill();
        UnknownPhotoException.ThrowUnless(_count < 8 && (_bits & ((1UL << _count) - 1)) == (1UL << _count) - 1);
        UnknownPhotoException.ThrowUnless(
            _next == _data.Length - 2 && _data[_next] == Marker && _data[_next + 1] == EndOfImage);
        return (_next, _count);
    }

    /// <summary>Takes in as many whole bytes as there is room for, stopping at a marker.</summary>
    private void Fill()
    {
        while (_count <= 56 && _next + 1 < _data.Length)
        {
            var one = _data[_next];
            if (one == Marker && _data[_next + 1] != 0)
                return;

            // An FF in the data carries a nought after it, which is no part of the data.
            _next += one == Marker ? 2 : 1;
            _bits = (_bits << 8) | one;
            _count += 8;
        }
    }
}
