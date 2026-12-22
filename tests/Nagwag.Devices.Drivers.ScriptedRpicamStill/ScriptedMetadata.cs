using System.Text;

namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// The metadata the stand-in writes after its still, as the utility's text format does: one name and value a line,
/// ending in a blank line. The long copy is more than a pipe holds, with the sensor's time on its last line.
/// </summary>
public static class ScriptedMetadata
{
    /// <summary>
    /// The sensor's time the stand-in names, in nanoseconds since 1970: 22 December 2026, 21:00:00.1234567 UTC.
    /// </summary>
    public const string WallClock = "1797973200123456700";

    /// <summary>A time no reader can read, with two letters O where the zeros belong.</summary>
    public const string JunkWallClock = "17979732OO123456700";

    /// <summary>How long the long metadata is at least, past what a pipe holds.</summary>
    public const int LongLength = 80 * 1024;

    /// <summary>A short block of metadata naming this time, as one still's.</summary>
    public static byte[] Short(string wallClock) =>
        Encoding.ASCII.GetBytes($"ExposureTime=33251\nFrameWallClock={wallClock}\nAnalogueGain=1.5\n\n");

    /// <summary>A block of metadata longer than a pipe holds, the good time on its last line.</summary>
    public static byte[] Long()
    {
        var text = new StringBuilder();
        while (text.Length < LongLength)
            text.Append("ColourGains=1.84,2.11\n");
        text.Append($"FrameWallClock={WallClock}\n\n");
        return Encoding.ASCII.GetBytes(text.ToString());
    }
}
