using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Nagwag.Devices.Drivers.ScriptedRpicamStill;

/// <summary>
/// The stand-in as the camera's open program: picture after picture on one pipe, each with its text after it, and
/// errors beside them, until it is asked to end.
/// </summary>
public static class ScriptedFeed
{
    /// <summary>How many more pictures it writes after it was asked, far more than a pipe holds.</summary>
    public const int PicturesAfterTheAsking = 3;

    /// <summary>How many pictures it takes until its light has settled.</summary>
    public const int PicturesUntilSettled = 3;

    /// <summary>How far apart its pictures are.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(50);

    /// <summary>What it writes on its errors beside each picture, so that they fill a pipe within a second.</summary>
    private static readonly byte[] Chatter = [.. Enumerable.Repeat((byte)'.', 8 * 1024)];

    /// <summary>One whole picture, made of the parts a JPEG has, four times as long as a pipe holds.</summary>
    // The bytes in between never reach FF, so none of them reads as a marker.
    public static IReadOnlyList<byte> Picture { get; } =
    [
        0xFF, 0xD8, 0xFF, 0xDA, 0x00, 0x02,
        .. Enumerable.Range(0, 256 * 1024).Select(at => (byte)(at % 200)),
        0xFF, 0xD9
    ];

    /// <summary>
    /// Sends pictures until this ends, and then as many more as a program that is ending still has.
    /// </summary>
    public static async Task SendUntilAsync(Task asked, Stream output, Stream errors)
    {
        int sent = 0;
        while (!asked.IsCompleted)
        {
            await SendAsync(output, errors, hasSettled: ++sent >= PicturesUntilSettled);
            await Task.Delay(Pace);
        }

        for (int more = 0; more < PicturesAfterTheAsking; more++) await SendAsync(output, errors, hasSettled: true);
    }

    /// <summary>Sends one picture, taken now, and some errors.</summary>
    private static async Task SendAsync(Stream output, Stream errors, bool hasSettled)
    {
        // The machine's own steady count, which every program on it shares.
        var now = (Int128)Stopwatch.GetTimestamp() * 1_000_000_000 / Stopwatch.Frequency;
        string text = string.Create(CultureInfo.InvariantCulture,
            $"SensorTimestamp={(long)now}\nAeState={(hasSettled ? 2 : 1)}\nSensorTemperature=40.000000\n\n");
        await output.WriteAsync(Picture.ToArray());
        await output.WriteAsync(Encoding.ASCII.GetBytes(text));
        await output.FlushAsync();
        await errors.WriteAsync(Chatter);
        await errors.FlushAsync();
    }
}
