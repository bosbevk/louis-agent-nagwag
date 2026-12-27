using System.Globalization;
using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// The text the still utility writes after a picture, one name and value a line: when it was taken, where the lens was,
/// what came of its focus and how warm the camera was. A value that is missing or can't be read is not said, never a
/// failure.
/// </summary>
internal sealed class StillMetadata
{
    /// <summary>The start of the line that names when the sensor's first row was exposed.</summary>
    private const string WallClockKey = "FrameWallClock=";

    /// <summary>The start of the line that names where the lens was, in dioptres.</summary>
    private const string LensKey = "LensPosition=";

    /// <summary>The start of the line that names what the focus was doing as the picture was taken.</summary>
    private const string FocusKey = "AfState=";

    /// <summary>The start of the line that names the camera's score of the focus.</summary>
    private const string ScoreKey = "FocusFoM=";

    /// <summary>The start of the line that names how warm the camera's own chip was, in °C.</summary>
    private const string TemperatureKey = "SensorTemperature=";

    /// <summary>The focus state of a lens that wasn't searching.</summary>
    private const string Idle = "0";

    /// <summary>The focus state of a search that hadn't ended yet.</summary>
    private const string Searching = "1";

    /// <summary>The focus state of a search that ended in focus.</summary>
    private const string InFocus = "2";

    /// <summary>The focus state of a search that ended without.</summary>
    private const string Failed = "3";

    /// <summary>The highest byte plain ASCII text holds.</summary>
    private const byte HighestAscii = 0x7F;

    private readonly string[] _lines;

    /// <summary>The metadata in these bytes, which says nothing when they aren't plain ASCII.</summary>
    public StillMetadata(ReadOnlySpan<byte> text) =>
        _lines = text.ContainsAnyInRange((byte)(HighestAscii + 1), byte.MaxValue)
            ? []
            : Encoding.ASCII.GetString(text).Split('\n');

    /// <summary>When the sensor's first row was exposed, in UTC, or none when the text doesn't say.</summary>
    // The line names it in nanoseconds since 1970.
    public DateTimeOffset? SensorTimeUtc =>
        long.TryParse(ValueOf(WallClockKey), NumberStyles.None, CultureInfo.InvariantCulture, out long since)
            ? DateTimeOffset.UnixEpoch.AddTicks(since / TimeSpan.NanosecondsPerTick)
            : null;

    /// <summary>
    /// How warm the camera's own chip was in °C, or none when the text gives no number such a chip can have.
    /// </summary>
    // A chip that is far too hot is printed as -20, so taken at its word it would be the coolest of all.
    public double? SensorCelsius =>
        ReadNumber(TemperatureKey) is { } celsius && ThermometerRange.Includes(Thermometer.CameraChip, celsius)
            ? celsius
            : null;

    /// <summary>What the camera says of its lens, read beside the focus this picture was asked for with.</summary>
    public PictureReading ReadingFor(PictureFocus asked) =>
        new(ReadNumber(LensKey), FocusAfter(asked), FocusScore());

    /// <summary>
    /// The number on the line that starts like this, or none. It may hold digits and one dot, so a sign or a comma is
    /// none.
    /// </summary>
    private double? ReadNumber(string key)
    {
        // The word "nan" reads as a number whatever is allowed, and too many digits read as infinity.
        bool isNumber = double.TryParse(ValueOf(key), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out double number);
        return isNumber && double.IsFinite(number) ? number : null;
    }

    /// <summary>
    /// What came of the focus. The camera says "not searching" of every held lens, and of a search that never began, so
    /// its state alone can't tell the two apart.
    /// </summary>
    private FocusResult FocusAfter(PictureFocus asked) => (asked, ValueOf(FocusKey)) switch
    {
        (PictureFocus.Automatic, InFocus) => FocusResult.Found,
        (PictureFocus.Automatic, Searching or Failed) => FocusResult.NotFound,
        (PictureFocus.Held or PictureFocus.AtDistance, Idle) => FocusResult.Held,
        _ => FocusResult.NotSaid
    };

    /// <summary>The camera's score of the focus, or none; a score below nothing is none.</summary>
    private int? FocusScore() =>
        int.TryParse(ValueOf(ScoreKey), NumberStyles.None, CultureInfo.InvariantCulture, out int score) ? score : null;

    /// <summary>
    /// What stands on the line that starts like this, or none when there isn't exactly one, it has no line end or it
    /// holds a zero byte.
    /// </summary>
    private string? ValueOf(string key)
    {
        // Each line ends with a line end, so what follows the last one was cut off: half of 12.5 would read as 1.
        string[] named = [.. _lines.Where(line => line.StartsWith(key, StringComparison.Ordinal))];
        bool isCutOff = _lines is [.., var last] && last.StartsWith(key, StringComparison.Ordinal);
        if (isCutOff || named is not [var only]) return null;

        // .NET passes over zero bytes at the end of a number, so a 46 with its end wiped out would read as 4.
        return only.Contains('\0') ? null : only[key.Length..];
    }
}
