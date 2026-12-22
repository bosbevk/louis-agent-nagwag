namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// The still the stand-in writes: 256 KiB of fixed bytes that start and end as a JPEG does, four times what a pipe
/// holds, so a reader that waits for the child to exit before reading never gets it. The broken copy is the same
/// length without the markers, so a check of the markers is the only thing telling the two apart.
/// </summary>
public static class ScriptedJpeg
{
    /// <summary>How long the still is.</summary>
    public const int Length = 256 * 1024;

    /// <summary>The still, starting FF D8 and ending FF D9.</summary>
    public static IReadOnlyList<byte> Bytes { get; } = Make(withMarkers: true);

    /// <summary>The same length of bytes, starting and ending with neither marker.</summary>
    public static IReadOnlyList<byte> WithoutMarkers { get; } = Make(withMarkers: false);

    /// <summary>The still with a thumbnail's own start and end markers inside it, as a still with EXIF holds.</summary>
    public static IReadOnlyList<byte> WithThumbnail { get; } = MakeWithThumbnail();

    /// <summary>The whole still, with a small thumbnail's markers halfway through it.</summary>
    private static byte[] MakeWithThumbnail()
    {
        var bytes = Make(withMarkers: true);
        int middle = Length / 2;
        bytes[middle] = 0xFF;
        bytes[middle + 1] = 0xD8;
        bytes[middle + 64] = 0xFF;
        bytes[middle + 65] = 0xD9;
        return bytes;
    }

    /// <summary>The bytes in between count up and wrap, so no run of them reads as a marker.</summary>
    private static byte[] Make(bool withMarkers)
    {
        var bytes = new byte[Length];
        for (int at = 0; at < Length; at++)
            bytes[at] = (byte)(at % 200);

        bytes[0] = withMarkers ? (byte)0xFF : (byte)0x00;
        bytes[1] = withMarkers ? (byte)0xD8 : (byte)0x00;
        bytes[^2] = withMarkers ? (byte)0xFF : (byte)0x00;
        bytes[^1] = withMarkers ? (byte)0xD9 : (byte)0x00;
        return bytes;
    }
}
