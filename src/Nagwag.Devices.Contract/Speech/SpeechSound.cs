using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;

namespace Nagwag.Devices.Contract.Speech;

/// <summary>
/// One finished sound a speaker can play: a whole WAV of 16-bit mono at 22,050 Hz. There is no other kind, so whoever
/// holds one needs no check of its format.
/// </summary>
/// <remarks>
/// A value object that is parsed, not validated: bytes from outside become one of these or nothing. Without it the
/// computer that makes the speech and the device that plays it would each write and check the same header.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SpeechSound
{
    /// <summary>How many samples make one second.</summary>
    public const int SampleRate = 22_050;

    /// <summary>One sample is 16 bits.</summary>
    public const int BytesPerSample = 2;

    /// <summary>How many bytes of samples make one second.</summary>
    public const int BytesPerSecond = SampleRate * BytesPerSample;

    /// <summary>How long the header in front of the samples is.</summary>
    public const int HeaderBytes = 44;

    /// <summary>The header's first two fields, which the file's own length leaves out.</summary>
    private const int UncountedBytes = 8;

    /// <summary>How long the header's part about the format is.</summary>
    private const int FormatBytes = 16;

    /// <summary>Where the header says how many bytes of samples follow it.</summary>
    private const int SampleCountAt = 40;

    /// <summary>The number that says the samples are plain ones, not squeezed smaller.</summary>
    private const short PlainSamples = 1;

    private const short Channels = 1;
    private const int BitsPerByte = 8;

    private readonly byte[] _wav;

    /// <summary>A sound over bytes already known to be good, and already its own.</summary>
    private SpeechSound(byte[] wav) => _wav = wav;

    /// <summary>The whole WAV, to be read and never changed.</summary>
    public ReadOnlyMemory<byte> Wav => _wav;

    /// <summary>How long it plays.</summary>
    public TimeSpan Duration =>
        TimeSpan.FromTicks((_wav.Length - HeaderBytes) * TimeSpan.TicksPerSecond / BytesPerSecond);

    /// <summary>
    /// A sound from bare samples, with the header written for them. None, or half a sample, is refused.
    /// </summary>
    public static SpeechSound FromSamples(ReadOnlySpan<byte> samples) =>
        TryFromSamples(samples, out var sound)
            ? sound
            : throw new ArgumentOutOfRangeException(nameof(samples), samples.Length, null);

    /// <summary>A sound from bare samples that came from outside. None, or half a sample, gives no sound.</summary>
    public static bool TryFromSamples(ReadOnlySpan<byte> samples, [NotNullWhen(true)] out SpeechSound? sound)
    {
        sound = null;
        if (samples.IsEmpty || samples.Length % BytesPerSample != 0)
            return false;

        var wav = new byte[HeaderBytes + samples.Length];
        WriteHeader(wav, samples.Length);
        samples.CopyTo(wav.AsSpan(HeaderBytes));
        sound = new SpeechSound(wav);
        return true;
    }

    /// <summary>
    /// Reads a WAV from outside: only this one format, whose header promises exactly the bytes that follow it.
    /// </summary>
    public static bool TryRead(ReadOnlySpan<byte> wav, [NotNullWhen(true)] out SpeechSound? sound)
    {
        sound = FindPromisedBytes(wav) == wav.Length ? new SpeechSound(wav.ToArray()) : null;
        return sound is not null;
    }

    /// <summary>
    /// How many bytes a sound that starts like this has in all, its header with them, or none when it is no sound of
    /// ours.
    /// </summary>
    public static long? FindPromisedBytes(ReadOnlySpan<byte> wav)
    {
        if (wav.Length < HeaderBytes)
            return null;

        // Read with its sign, so a number too large for a sound of ours is less than one sample too.
        var sampleBytes = BinaryPrimitives.ReadInt32LittleEndian(wav[SampleCountAt..]);
        if (sampleBytes < BytesPerSample || sampleBytes % BytesPerSample != 0)
            return null;

        // Only one header is right for this many bytes, so it is written out and the two are compared.
        Span<byte> expected = stackalloc byte[HeaderBytes];
        WriteHeader(expected, sampleBytes);
        return wav[..HeaderBytes].SequenceEqual(expected) ? (long)HeaderBytes + sampleBytes : null;
    }

    /// <summary>
    /// Whether this is the start of a WAV whose end is missing. Something that is no WAV at all isn't cut short.
    /// </summary>
    public static bool IsCutShort(ReadOnlySpan<byte> wav)
    {
        // A WAV starts with these four letters, and of a very short one only the first few may be there.
        var mark = "RIFF"u8;
        var seen = Math.Min(wav.Length, mark.Length);
        if (!wav[..seen].SequenceEqual(mark[..seen]))
            return false;

        if (wav.Length < HeaderBytes)
            return true;

        // Any number can stand here, so it is read without a sign and added up where it can't run over.
        long promised = BinaryPrimitives.ReadUInt32LittleEndian(wav[4..]);
        return wav.Length < promised + UncountedBytes;
    }

    /// <summary>Writes the one header that is right for this many bytes of samples.</summary>
    private static void WriteHeader(Span<byte> header, int sampleBytes)
    {
        // What the file is, and how much of it follows.
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], HeaderBytes - UncountedBytes + sampleBytes);
        "WAVE"u8.CopyTo(header[8..]);

        // The format, the only one there is.
        "fmt "u8.CopyTo(header[12..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], FormatBytes);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], PlainSamples);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], Channels);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], BytesPerSecond);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], BytesPerSample);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], BytesPerSample * BitsPerByte);

        // The samples come next, and this is how many bytes of them.
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[SampleCountAt..], sampleBytes);
    }
}
