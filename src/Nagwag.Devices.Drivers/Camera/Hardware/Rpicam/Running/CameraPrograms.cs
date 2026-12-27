using System.Diagnostics;
using ThreadState = System.Diagnostics.ThreadState;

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

    /// <summary>
    /// The camera program among these that isn't over yet, one that may use the camera before one that holds no memory,
    /// or none.
    /// </summary>
    public RunningProgram? FindAmong(IEnumerable<RunningProgram> programs) =>
        programs.Where(program => IsACameras(program.Name) && !program.HasEnded)
            .OrderBy(program => program.MemoryBytes == 0)
            .FirstOrDefault();

    /// <summary>Whether a program of this name is one of the camera's.</summary>
    private bool IsACameras(string name) =>
        nameStarts.Any(start => name.StartsWith(start, StringComparison.Ordinal));

    /// <summary>What one process is, or none when it has just gone. Only a camera program is asked for more.</summary>
    private RunningProgram? ReadProgram(Process process)
    {
        try
        {
            var program = new RunningProgram(process.Id, process.ProcessName);
            return IsACameras(program.Name) ? ReadMore(process, program) : program;
        }
        catch (InvalidOperationException)
        {
            // It ended between the list and this question, so it holds no camera any more.
            return null;
        }
    }

    /// <summary>
    /// The same program with its start, its memory and, when it holds none, its threads. What can't be read stays
    /// unknown, and one that ended meanwhile throws.
    /// </summary>
    private static RunningProgram ReadMore(Process process, RunningProgram program)
    {
        var memory = ReadOrNone(() => process.WorkingSet64);
        return program with
        {
            StartedAtUtc = ReadOrNone(() => process.StartTime.ToUniversalTime()),
            MemoryBytes = memory,
            Threads = memory == 0 ? ReadThreads(process) : []
        };
    }

    /// <summary>
    /// How each thread of this process is, or none at all when the system wouldn't say. .NET leaves out a thread it
    /// can't read, so an empty list never means that every thread has ended.
    /// </summary>
    private static IReadOnlyList<ThreadState> ReadThreads(Process process)
    {
        try
        {
            var threads = process.Threads;
            try
            {
                return [.. threads.Cast<ProcessThread>().Select(thread => thread.ThreadState)];
            }
            finally
            {
                foreach (ProcessThread thread in threads)
                    thread.Dispose();
            }
        }
        catch (Exception unread) when (unread is not InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>This number, or none when the system wouldn't give it.</summary>
    private static T? ReadOrNone<T>(Func<T> read) where T : struct
    {
        try
        {
            return read();
        }
        catch (Exception unread) when (unread is not InvalidOperationException)
        {
            return null;
        }
    }
}
