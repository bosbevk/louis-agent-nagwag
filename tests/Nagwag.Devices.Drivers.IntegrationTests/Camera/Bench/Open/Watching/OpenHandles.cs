using System.Globalization;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// How many files, pipes and sockets a program holds open, from the kernel's own list below this folder. A number that
/// only grows is a leak.
/// </summary>
internal sealed class OpenHandles(string procRoot, int pid)
{
    /// <summary>This program's own, on the machine it runs on.</summary>
    public static OpenHandles OfThisProgram { get; } = new("/proc", Environment.ProcessId);

    /// <summary>How many there are now, or none when the kernel doesn't say.</summary>
    public int? Count()
    {
        // A look at its own list opens that list, so a program always counts one more than it held.
        string folder = Path.Combine(procRoot, pid.ToString(CultureInfo.InvariantCulture), "fd");
        try
        {
            return Directory.EnumerateFileSystemEntries(folder).Count();
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
