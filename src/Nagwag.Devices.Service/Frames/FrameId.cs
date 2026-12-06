using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// A kept picture's id: 128 random bits, so no one can guess another's, written as 22 URL-safe characters. Each id
/// has exactly one text.
/// </summary>
public readonly record struct FrameId
{
    private const int ByteCount = 16;
    private const int TextLength = 22;

    private readonly UInt128 _bits;

    private FrameId(UInt128 bits) => _bits = bits;

    /// <summary>A new id, from the system's cryptographic random numbers.</summary>
    public static FrameId New()
    {
        Span<byte> bytes = stackalloc byte[ByteCount];
        RandomNumberGenerator.Fill(bytes);
        return new FrameId(BinaryPrimitives.ReadUInt128BigEndian(bytes));
    }

    /// <summary>Reads an id from its text, only when the text is the one this id writes.</summary>
    public static bool TryParse(string? text, out FrameId id)
    {
        id = default;
        if (text is not { Length: TextLength })
            return false;

        // This form of the decoder answers a bad text with a status, where TryDecodeFromChars would throw.
        Span<byte> bytes = stackalloc byte[ByteCount];
        var status = Base64Url.DecodeFromChars(text, bytes, out _, out var written);
        if (status != OperationStatus.Done || written != ByteCount)
            return false;

        // Only the one text these bits are written as. The decoder refuses the others it knows today, and writing
        // the bits back holds the rule whatever a later decoder lets through.
        var read = new FrameId(BinaryPrimitives.ReadUInt128BigEndian(bytes));
        if (!string.Equals(read.ToString(), text, StringComparison.Ordinal))
            return false;

        id = read;
        return true;
    }

    /// <summary>The id's 22 characters, from A-Z, a-z, 0-9, - and _, with no padding.</summary>
    public override string ToString()
    {
        Span<byte> bytes = stackalloc byte[ByteCount];
        BinaryPrimitives.WriteUInt128BigEndian(bytes, _bits);
        return Base64Url.EncodeToString(bytes);
    }
}
