using System.Diagnostics;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The camera programs that run on this machine, whoever started them, each known by how its name starts.
/// </summary>
internal sealed class CameraPrograms(params string[] nameStarts)
{
    /// <summary>Raspberry Pi's camera programs, by their names today and the ones they had before.</summary>
    public static CameraPrograms OnTheBoard { get; } = new("rpicam-", "libcamera-");

    /// <summary>One that runs now, or none. It throws when the system's list can't be read.</summary>
    public RunningProgram? FindRunning()
    {
        var processes = Process.GetProcesses();
        try
        {
            return FindAmong(processes.Select(ReadProgram).OfType<RunningProgram>());
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    /// <summary>The first camera program among these, or none.</summary>
    public RunningProgram? FindAmong(IEnumerable<RunningProgram> programs) =>
        programs.FirstOrDefault(program =>
            nameStarts.Any(start => program.Name.StartsWith(start, StringComparison.Ordinal)));

    /// <summary>What one process is, or none when it has just gone.</summary>
    private static RunningProgram? ReadProgram(Process process)
    {
        try
        {
            return new RunningProgram(process.Id, process.ProcessName);
        }
        catch (InvalidOperationException)
        {
            // It ended between the list and this question, so it holds no camera any more.
            return null;
        }
    }
}
