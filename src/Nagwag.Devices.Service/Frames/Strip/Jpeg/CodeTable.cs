namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>One of a picture's code tables: what symbol the next bits stand for, and the other way round.</summary>
internal sealed class CodeTable
{
    /// <summary>The symbol that says the rest of a block is noughts.</summary>
    public const int EndOfBlock = 0x00;

    /// <summary>The symbol for sixteen noughts in a row, the one without a value that doesn't end its block.</summary>
    public const int SixteenNoughts = 0xF0;

    private const int LongestCode = 16;

    /// <summary>Codes of up to this many bits are found in one look.</summary>
    private const int QuickBits = 9;

    private readonly ushort[] _quick = new ushort[1 << QuickBits];
    private readonly int[] _smallest = new int[LongestCode + 1];
    private readonly int[] _past = new int[LongestCode + 1];
    private readonly int[] _firstAt = new int[LongestCode + 1];
    private readonly byte[] _symbols;

    // The same table the other way round: each symbol's code and its length, a length of nought for none.
    private readonly ushort[] _codeOf = new ushort[256];
    private readonly byte[] _lengthOf = new byte[256];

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
            KeepCodes(length, code, _symbols.AsSpan(next, count));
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

    /// <summary>The code this table writes a symbol with. A symbol it has no code for refuses the picture.</summary>
    public (uint Code, int Length) CodeOf(int symbol)
    {
        UnknownPhotoException.ThrowUnless(_lengthOf[symbol] != 0);
        return (_codeOf[symbol], _lengthOf[symbol]);
    }

    /// <summary>Keeps one length's codes under their symbols.</summary>
    private void KeepCodes(int length, int first, ReadOnlySpan<byte> symbols)
    {
        for (var at = 0; at < symbols.Length; at++)
        {
            _codeOf[symbols[at]] = (ushort)(first + at);
            _lengthOf[symbols[at]] = (byte)length;
        }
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
