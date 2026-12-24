using System.Globalization;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Motors.Hardware.OneWire;

/// <summary>
/// The DS18B20 probe with this id, on one of the board's 1-Wire lines. It gives the temperature the probe has just
/// measured or why there is none, and never a guess.
/// </summary>
/// <remarks>
/// Adapter, over the driver the Linux kernel has for these probes, which keeps a small text file for each one. The
/// kernel does the talking on the line, whose timing no program of ours could hold.
/// </remarks>
/// <seealso href="https://docs.kernel.org/w1/slaves/w1_therm.html">the kernel's page on its driver, with the file's two lines</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class OneWireTemperatureProbe : ITemperatureProbe
{
    /// <summary>The folder where the kernel lists every probe, whichever of its lines each one is on.</summary>
    internal const string KernelFolder = "/sys/bus/w1/devices";

    /// <summary>How the id of every probe of this kind begins.</summary>
    private const string IdStart = "28-";

    /// <summary>How many hex digits follow that, the probe's own number.</summary>
    private const int IdDigits = 12;

    /// <summary>How many bytes a probe sends, its check byte the last.</summary>
    private const int BytesSent = 9;

    /// <summary>The coldest and the warmest its maker says it can measure, in thousandths of a degree.</summary>
    private const int ColdestMillidegrees = -55_000, WarmestMillidegrees = 125_000;

    /// <summary>What stands before the temperature in the file.</summary>
    private const string TemperatureMark = "t=";

    private readonly string _file;
    private readonly Func<string, string> _readText;

    /// <summary>The probe with this id, "28-" and twelve lowercase hex digits; any other id is refused.</summary>
    public OneWireTemperatureProbe(string id) : this(KernelFolder, id, File.ReadAllText)
    {
    }

    /// <summary>The probe with this id among those listed in this folder, whose file is read with this.</summary>
    internal OneWireTemperatureProbe(string folder, string id, Func<string, string> readText)
    {
        // The id becomes part of a path, so nothing that could lead elsewhere gets that far.
        if (!IsProbeId(id)) throw new ArgumentException(null, nameof(id));

        _file = $"{folder}/{id}/w1_slave";
        _readText = readText;
    }

    /// <inheritdoc />
    // Reading the file makes the probe measure, and the kernel answers only once it has, so this holds the caller's
    // thread for as long as that takes.
    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<TemperatureReading>(cancellationToken)
            : Task.FromResult(Read());

    /// <summary>Has the probe measure, and says what came of it.</summary>
    private TemperatureReading Read()
    {
        try
        {
            return ReadingFrom(_readText(_file));
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            // Not listed, gone while it was read, or not ours to read: no probe answers here, whichever it was.
            return new TemperatureReading(TemperatureFault.ProbeMissing);
        }
    }

    /// <summary>
    /// What the file's text says: the bytes the probe sent with the kernel's check, then the temperature.
    /// </summary>
    private static TemperatureReading ReadingFrom(string text)
    {
        // The kernel leaves the file empty when it got no whole answer, as from a probe that was pulled out.
        if (text.Length is 0) return new TemperatureReading(TemperatureFault.ProbeMissing);

        // Both lines end in a line break. Without the last one the number may be cut short, and half of it reads as
        // cool.
        if (text.Split('\n') is not [var checkLine, var temperatureLine, ""] ||
            checkLine.Split(' ') is not [.. var sent, ":", _, var verdict] ||
            !TryParseBytes(sent, out byte[] bytes))
            return new TemperatureReading(TemperatureFault.CheckFailed);

        // Before the check, which nine zeros pass: a shorted line would read as a cool 0 °C.
        if (bytes.All(sentByte => sentByte is 0x00) || bytes.All(sentByte => sentByte is 0xFF))
            return new TemperatureReading(TemperatureFault.LineDead);

        if (verdict is not "YES") return new TemperatureReading(TemperatureFault.CheckFailed);
        if (!HasTheFixedBytes(bytes)) return new TemperatureReading(TemperatureFault.FixedBytesWrong);
        if (IsPowerOnValue(bytes)) return new TemperatureReading(TemperatureFault.PowerOnValue);

        if (!TryParseMillidegrees(temperatureLine, out int millidegrees))
            return new TemperatureReading(TemperatureFault.CheckFailed);

        return millidegrees is < ColdestMillidegrees or > WarmestMillidegrees
            ? new TemperatureReading(TemperatureFault.OutOfRange)
            : new TemperatureReading(millidegrees / 1000.0);
    }

    /// <summary>
    /// Whether this is the 85 °C a probe holds from power on until it has measured, and not a motor that is that hot.
    /// </summary>
    // The seventh byte tells the two apart. The fifth and the last aren't asked: they change with how many bits the
    // probe measures at.
    private static bool IsPowerOnValue(byte[] bytes) => bytes is [0x50, 0x05, _, _, _, _, 0x0C, ..];

    /// <summary>
    /// Whether the two bytes that never change in a genuine probe are right. Some copies have others there, and one
    /// that loses its power as it measures, or can't measure at all, may answer a cool 25 °C or its last reading.
    /// </summary>
    // The seventh byte isn't asked: the maker's sheet gives only its value from power on.
    private static bool HasTheFixedBytes(byte[] bytes) => bytes is [_, _, _, _, _, 0xFF, _, 0x10, _];

    /// <summary>Whether this has the shape of a probe's id, as the kernel writes one.</summary>
    private static bool IsProbeId(string id) =>
        id.Length == IdStart.Length + IdDigits &&
        id.StartsWith(IdStart, StringComparison.Ordinal) &&
        id[IdStart.Length..].All(char.IsAsciiHexDigitLower);

    /// <summary>Reads the bytes the probe sent, and says no when they aren't all there.</summary>
    private static bool TryParseBytes(string[] sent, out byte[] bytes)
    {
        bytes = new byte[BytesSent];
        if (sent.Length != BytesSent) return false;

        for (int at = 0; at < BytesSent; at++)
            if (!byte.TryParse(sent[at], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bytes[at]))
                return false;

        return true;
    }

    /// <summary>Reads the temperature at the end of its line, in thousandths of a degree.</summary>
    private static bool TryParseMillidegrees(string line, out int millidegrees)
    {
        millidegrees = 0;
        string last = line.Split(' ')[^1];

        return last.StartsWith(TemperatureMark, StringComparison.Ordinal) &&
               int.TryParse(last.AsSpan(TemperatureMark.Length), NumberStyles.AllowLeadingSign,
                   CultureInfo.InvariantCulture, out millidegrees);
    }
}
