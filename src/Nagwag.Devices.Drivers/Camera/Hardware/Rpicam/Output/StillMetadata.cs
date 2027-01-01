using System.Globalization;
using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>
/// The text the still utility writes after a picture, one name and value a line: when it was taken, where the lens was,
/// what came of its focus, which part of the view it shows, its light and how warm the camera was. A value that is
/// missing or can't be read is not said, never a failure.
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

    /// <summary>The start of the line that names which part of the sensor the picture shows.</summary>
    private const string CropKey = "ScalerCrop=";

    /// <summary>The start of the line that names how long the picture was exposed, in microseconds.</summary>
    private const string ExposureKey = "ExposureTime=";

    /// <summary>The start of the line that names how many times the sensor raised its signal.</summary>
    private const string GainKey = "AnalogueGain=";

    /// <summary>The start of the line that names how much light the camera worked out that there is, in lux.</summary>
    private const string LuxKey = "Lux=";

    /// <summary>
    /// The mean of a picture, as a share of white, for each microsecond, gain and lux that made it. It is worked out
    /// from the reference picture in the tuning file of this camera (imx708.json, rpi.lux): a mean of 8627 out of 65536
    /// at 10672 µs, a gain of 1.12 and 977 lux.
    /// </summary>
    private const double BrightnessForEach = 8627.0 / 65536 / (10672 * 1.12 * 977);

    /// <summary>The start of the line that names the sensor's time, in nanoseconds since the board started.</summary>
    private const string SensorTimeKey = "SensorTimestamp=";

    /// <summary>The start of the line that names what the camera was doing about the light.</summary>
    private const string LightStateKey = "AeState=";

    /// <summary>The state of a camera that has settled on the light. It names others for one still looking.</summary>
    private const string LightSettled = "2";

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

    /// <summary>
    /// When the sensor's first row was exposed, in nanoseconds since the board started, or none when the text doesn't
    /// say. That count never jumps when the clock is corrected.
    /// </summary>
    public long? SensorNanoseconds =>
        long.TryParse(ValueOf(SensorTimeKey), NumberStyles.None, CultureInfo.InvariantCulture, out long since)
            ? since
            : null;

    /// <summary>Whether the camera says that it has settled on the light. One that doesn't say hasn't.</summary>
    public bool HasLightSettled => ValueOf(LightStateKey) is LightSettled;

    /// <summary>
    /// About how bright the picture is on the whole, as a share of white, or none when one of its numbers is missing.
    /// The camera worked its lux out from that very brightness, the exposure and the gain, so this turns that round.
    /// </summary>
    public double? Brightness =>
        ReadWholeNumber(ExposureKey) * ReadNumber(GainKey) * ReadNumber(LuxKey) * BrightnessForEach;

    /// <summary>
    /// What the camera says of its lens, read beside the focus this picture was asked for with, and of the part it
    /// shows and its light. The text says nothing of the picture's own size.
    /// </summary>
    public PictureReading ReadingFor(PictureFocus asked)
    {
        var crop = CropReading.ReadFrom(ValueOf(CropKey));
        return new PictureReading(ReadNumber(LensKey), FocusAfter(asked), ReadWholeNumber(ScoreKey))
        {
            Framing = new FramingReading(crop?.Shown, crop?.RealPixels, null),
            Light = new LightReading(ExposureTime(), ReadNumber(GainKey))
        };
    }

    /// <summary>How long the picture was exposed, which the text gives in microseconds, or none.</summary>
    private TimeSpan? ExposureTime() =>
        ReadWholeNumber(ExposureKey) is { } time ? TimeSpan.FromMicroseconds(time) : null;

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

    /// <summary>The whole number on the line that starts like this, or none; one below nothing is none.</summary>
    private int? ReadWholeNumber(string key) =>
        int.TryParse(ValueOf(key), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;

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
