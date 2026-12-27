using System.Globalization;

namespace Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;

/// <summary>
/// The thermometer of the Pi this program runs on. A machine that has no such chip simply gives no temperature.
/// </summary>
/// <remarks>
/// Adapter, over the folder in which the Linux kernel lists whatever it can measure the warmth of: a folder for each,
/// with its name in one small file and its temperature in another.
/// </remarks>
/// <seealso href="https://www.kernel.org/doc/Documentation/ABI/testing/sysfs-class-thermal">the kernel's page on that folder</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class SysfsPiThermometer : IPiThermometer
{
    /// <summary>The folder where the kernel lists them, each as a zone.</summary>
    internal const string KernelFolder = "/sys/class/thermal";

    /// <summary>What the kernel calls the Pi's own chip. A zone's number says nothing of what it measures.</summary>
    private const string ChipName = "cpu-thermal";

    private readonly string _folder;
    private readonly Func<string, string> _readText;

    /// <summary>This Pi's own thermometer. Nothing is read yet.</summary>
    public SysfsPiThermometer() : this(KernelFolder, File.ReadAllText)
    {
    }

    /// <summary>The thermometer listed in this folder, whose files are read with this.</summary>
    internal SysfsPiThermometer(string folder, Func<string, string> readText) =>
        (_folder, _readText) = (folder, readText);

    /// <inheritdoc />
    // The kernel answers on the caller's own thread, and nothing can call it off once it is asked.
    public Task<double?> ReadCelsiusAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<double?>(cancellationToken)
            : Task.FromResult(ReadCelsius());

    /// <summary>Reads the chip's temperature, or none when it isn't listed or can't be read.</summary>
    private double? ReadCelsius()
    {
        try
        {
            string? chip = Directory.EnumerateDirectories(_folder, "thermal_zone*").FirstOrDefault(IsTheChip);
            return chip is null ? null : ParseCelsius(_readText(Path.Combine(chip, "temp")));
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            // Not there, not ours to read, or an error the kernel gave in place of a number.
            return null;
        }
    }

    /// <summary>Whether this zone is the Pi's own chip.</summary>
    private bool IsTheChip(string zone) => _readText(Path.Combine(zone, "type")) is $"{ChipName}\n";

    /// <summary>The temperature in the kernel's text, a whole number of thousandths of a degree on one line.</summary>
    private static double? ParseCelsius(string text)
    {
        // The kernel ends the number with a line end. Without it the number may be cut off, and a part reads as cool.
        if (text.Split('\n') is not [var number, ""]) return null;

        return int.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int millidegrees)
            ? millidegrees / 1000.0
            : null;
    }
}
