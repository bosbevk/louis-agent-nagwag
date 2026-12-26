using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The stand-ins a test started, told apart from every other program by their number, their name and their start. A
/// number alone says nothing, since the system gives it to another program once its owner has ended.
/// </summary>
internal sealed class StandInChildren(DateTimeOffset testStarted)
{
    /// <summary>
    /// How far apart the system's own records of one moment may be: a process's start and a file's writing are told by
    /// clocks that tick coarsely.
    /// </summary>
    private static readonly TimeSpan ClockSlack = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The child with this written number while it still runs, or none once it is gone, even if another program has its
    /// number now.
    /// </summary>
    public Process? FindRunning(int id, DateTimeOffset idsWritten)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            // No process has that id any more.
            return null;
        }

        if (Includes(process, idsWritten)) return process;
        process.Dispose();
        return null;
    }

    /// <summary>
    /// Whether this process still runs and is a stand-in this test started; one the system won't tell of is not.
    /// </summary>
    public bool Includes(Process process, DateTimeOffset idsWritten)
    {
        try
        {
            // Opened first and held: Windows gives no other program the id while it is, so a kill later hits this one.
            _ = process.SafeHandle;
            return !process.HasExited &&
                   Fits(process.ProcessName, new DateTimeOffset(process.StartTime), idsWritten);
        }
        catch (Exception withheld) when (withheld is InvalidOperationException or Win32Exception)
        {
            // It ended while it was asked, or the system won't tell of it.
            return false;
        }
    }

    /// <summary>
    /// Whether a process of this name and start can be one that wrote its number in this test, by this moment.
    /// </summary>
    public bool Fits(string name, DateTimeOffset started, DateTimeOffset idsWritten)
    {
        // An id is given again only once its process has ended, so whoever got it next started after it was written.
        return string.Equals(name, StandInStill.Name, StringComparison.Ordinal) &&
               started >= testStarted - ClockSlack && started <= idsWritten + ClockSlack;
    }
}
