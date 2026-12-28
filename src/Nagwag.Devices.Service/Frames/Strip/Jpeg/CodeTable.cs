namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>One of a picture's code tables, which says what symbol the next bits stand for.</summary>
internal sealed class CodeTable
{
    private const int LongestCode = 16;

    /// <summary>Codes of up to this many bits are found in one look.</summary>
    private const int QuickBits = 9;

    private readonly ushort[] _quick = new ushort[1 << QuickBits];
    private readonly int[] _smallest = new int[LongestCode + 1];
    private readonly int[] _past = new int[LongestCode + 1];
    private readonly int[] _firstAt = new int[LongestCode + 1];
    private readonly byte[] _symbols;

    /// <summary>A table from how many codes each length has, and their symbols in the codes' order.</summary>
    public CodeTable(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> symbols)
    {
        _symbols = symbols.ToArray();
        var code = 0;
        var next = 0;
        for (var length = 1; length <= LongestCode; length++)
        {
            var count = counts[length - 1];
            UnknownPhotoException.ThrowUnless(code + count <= 1 << length);
            _smallest[length] = code;
            _firstAt[length] = next;
            _past[length] = code + count;
            KeepQuick(length, code, _symbols.AsSpan(next, count));
            next += count;
            code = (code + count) << 1;
        }
    }

    /// <summary>Reads the next code and gives its symbol.</summary>
    public int Next(ref BitReader reader)
    {
        var quick = _quick[reader.Peek(QuickBits)];
        if (quick != 0)
        {
            reader.Skip(quick >> 8);
            return quick & 0xFF;
        }

        var all = reader.Peek(LongestCode);
        for (var length = QuickBits + 1; length <= LongestCode; length++)
        {
            var code = all >> (LongestCode - length);
            if (code >= _smallest[length] && code < _past[length])
            {
                reader.Skip(length);
                return _symbols[_firstAt[length] + code - _smallest[length]];
            }
        }

        throw new UnknownPhotoException();
    }

    /// <summary>Writes one length's short codes into the quick look, under every ending they can have.</summary>
    private void KeepQuick(int length, int first, ReadOnlySpan<byte> symbols)
    {
        if (length > QuickBits)
            return;

        var endings = 1 << (QuickBits - length);
        for (var at = 0; at < symbols.Length; at++)
            _quick.AsSpan((first + at) * endings, endings).Fill((ushort)((length << 8) | symbols[at]));
    }
}
