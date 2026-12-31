using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Failures;

/// <summary>Why the disk took no photo.</summary>
internal static class DiskFault
{
    /// <summary>What Windows calls a disk that is full.</summary>
    private const int WindowsDiskFull = unchecked((int)0x80070070);

    /// <summary>The same, as some of its calls say it.</summary>
    private const int WindowsHandleDiskFull = unchecked((int)0x80070027);

    /// <summary>What Linux calls it.</summary>
    private const int LinuxNoSpace = 28;

    /// <summary>The failure for photos that take all the room the settings give them, as good as full.</summary>
    public static IOException MakeFull() => new(message: null, WindowsDiskFull);

    /// <summary>What a photo was lost to when this went wrong.</summary>
    public static LossCause FindCause(Exception failure) =>
        failure is IOException { HResult: WindowsDiskFull or WindowsHandleDiskFull or LinuxNoSpace }
            ? LossCause.DiskFull
            : LossCause.DiskFailed;
}
