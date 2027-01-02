using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

/// <summary>
/// A camera program as a real child process, started from a fixed path with its arguments passed one by one as data,
/// never through a shell, and its output and errors read by the adapter.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal sealed class ProcessCameraChild : ICameraChild
{
    private readonly Process _process;

    /// <summary>
    /// Starts the program at this path with these arguments, or throws why it couldn't. One that can be asked to end
    /// has its input open for that.
    /// </summary>
    public ProcessCameraChild(string path, IReadOnlyList<string> arguments, bool canBeAsked = false)
    {
        var start = new ProcessStartInfo(path)
        {
            RedirectStandardInput = canBeAsked,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,

            // In a session of its own, so a stop key or a closed window, which ends our program in order, never cuts
            // short the still that stop waits for.
            StartDetached = true
        };

        // Only a program that is asked to end runs on for ever, so should ours be killed, the system ends that one with
        // it. A photo's ends by itself, and a kill in the middle of it can leave the camera stuck.
        if (canBeAsked && (OperatingSystem.IsLinux() || OperatingSystem.IsWindows()))
            start.KillOnParentExit = true;
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);

        _process = new Process { StartInfo = start };
        try
        {
            _process.Start();
        }
        catch
        {
            // A program that couldn't start leaves nothing behind.
            _process.Dispose();
            throw;
        }

        if (canBeAsked) Input = _process.StandardInput.BaseStream;
    }

    /// <inheritdoc />
    public Stream? Input { get; }

    /// <inheritdoc />
    public Stream Output => _process.StandardOutput.BaseStream;

    /// <inheritdoc />
    public Stream Errors => _process.StandardError.BaseStream;

    /// <inheritdoc />
    public bool HasExited => _process.HasExited;

    /// <inheritdoc />
    public int ExitCode => _process.ExitCode;

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken) =>
        _process.WaitForExitAsync(cancellationToken);

    /// <inheritdoc />
    public void Kill()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (Exception failure) when (failure is Win32Exception or InvalidOperationException or AggregateException)
        {
            // What the kill documents for a process ending, gone or with a part of its tree out of reach: the wait
            // for its end, within the reap bound, decides whether it went.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // A process leaves an input open once somebody has taken it, so it is closed here.
        Input?.Dispose();
        _process.Dispose();
    }
}
