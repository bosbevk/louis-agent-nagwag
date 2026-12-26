using System.Globalization;
using System.Text;

namespace Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

/// <summary>
/// One pulse's switch as the Linux kernel shows it, a file that reads 1 or 0. It outlives the program that set it, so a
/// pulse a dead program left on still reads as on here.
/// </summary>
/// <seealso href="https://docs.kernel.org/driver-api/pwm.html">the kernel's page on pulses, with its sysfs files</seealso>
internal sealed class SysfsPwmEnable : IPwmEnable
{
    /// <summary>The longest a channel's files may take to become ours to write.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    /// <summary>The time between two looks at them.</summary>
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(10);

    private readonly string _chipFolder;
    private readonly string _channel;
    private readonly string _enableFile;
    private readonly string[] _files;
    private readonly TimeProvider _clock;
    private readonly Action<TimeSpan> _pause;

    /// <summary>The switch of this channel of the chip laid out in this folder.</summary>
    internal SysfsPwmEnable(string chipFolder, int channel, TimeProvider clock, Action<TimeSpan> pause)
    {
        _chipFolder = chipFolder;
        _channel = channel.ToString(CultureInfo.InvariantCulture);
        _enableFile = Path.Combine(ChannelFolder, "enable");
        _files = [_enableFile, Path.Combine(ChannelFolder, "period"), Path.Combine(ChannelFolder, "duty_cycle")];
        _clock = clock;
        _pause = pause;
    }

    /// <summary>Where the kernel puts the channel's files, once it is exported.</summary>
    private string ChannelFolder => Path.Combine(_chipFolder, $"pwm{_channel}");

    /// <summary>The switch of this channel of this one of the board's own pulse chips.</summary>
    public static SysfsPwmEnable Create(int chip, int channel) =>
        new($"/sys/class/pwm/pwmchip{chip}", channel, TimeProvider.System, Thread.Sleep);

    /// <inheritdoc />
    public bool IsOn()
    {
        MakeReady();

        return File.ReadAllText(_enableFile).Trim() switch
        {
            "1" => true,
            "0" => false,
            _ => throw new IOException()
        };
    }

    /// <inheritdoc />
    public void TurnOff() => Write(_enableFile, "0");

    /// <summary>
    /// Exports the channel when it isn't there, and waits until every one of its files may be written: this one's and
    /// the two the library writes.
    /// </summary>
    private void MakeReady()
    {
        // The kernel refuses to export a channel twice, and a dead program's is still there.
        if (!Directory.Exists(ChannelFolder)) Write(Path.Combine(_chipFolder, "export"), _channel);

        // The board's own rule hands the files to this program a moment after the export, not with it.
        long asked = _clock.GetTimestamp();
        while (!_files.All(CanBeWritten))
        {
            if (_clock.GetElapsedTime(asked) >= LongestWait) throw new TimeoutException();

            _pause(BetweenLooks);
        }
    }

    /// <summary>Whether this file is there and this program may write it. Asking writes nothing.</summary>
    private static bool CanBeWritten(string path)
    {
        try
        {
            using var file = OpenToWrite(path);
            return true;
        }
        catch (Exception notYet) when (notYet is FileNotFoundException or DirectoryNotFoundException
                                           or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Writes this to one of the kernel's files, which acts on it at once.</summary>
    private static void Write(string path, string text)
    {
        using var file = OpenToWrite(path);
        file.Write(Encoding.ASCII.GetBytes(text));
    }

    /// <summary>
    /// Opens one of the kernel's files, never making one that isn't there. The library may have it open too, and
    /// nothing is held back, so whatever a write meets shows at the write.
    /// </summary>
    private static FileStream OpenToWrite(string path) =>
        new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, bufferSize: 0);
}
