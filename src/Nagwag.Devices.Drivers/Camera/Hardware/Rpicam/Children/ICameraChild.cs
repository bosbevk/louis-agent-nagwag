namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

/// <summary>
/// One running camera program, as the adapter needs it: its input if it can be asked to end, its two output streams,
/// whether and how it ended, a wait for its end, and a kill. A kill that fails says nothing, since the wait for the
/// end decides.
/// </summary>
/// <remarks>
/// Humble Object. The wrapper over a real process holds no rule of its own, so every rule of the adapter, its caps,
/// its bounds and what it does with a child that never ends, is tested on a double, including a child no kill can
/// end, which no real process can be made into.
/// </remarks>
internal interface ICameraChild : IDisposable
{
    /// <summary>
    /// Where the program is asked to end, or none for one that can't be asked, as a single still can't. It stays open
    /// until the program is let go.
    /// </summary>
    Stream? Input => null;

    /// <summary>What the program writes as its pictures.</summary>
    Stream Output { get; }

    /// <summary>What the program writes as its errors.</summary>
    Stream Errors { get; }

    /// <summary>Whether the program has ended.</summary>
    bool HasExited { get; }

    /// <summary>The program's exit code, once it has ended.</summary>
    int ExitCode { get; }

    /// <summary>Waits until the program has ended, or the wait is called off.</summary>
    Task WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>Kills the program and anything it started, at once, with no grace.</summary>
    void Kill();
}
