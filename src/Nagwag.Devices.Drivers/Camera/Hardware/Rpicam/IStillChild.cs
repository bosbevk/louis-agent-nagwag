namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// One running still utility, as the adapter needs it: its two output streams, whether and how it ended, a wait for
/// its end, and a kill. A kill that fails says nothing, since the wait for the end decides.
/// </summary>
/// <remarks>
/// Humble Object. The wrapper over a real process holds no rule of its own, so every rule of the adapter, its caps,
/// its reap bound and what it does with a child that never ends, is tested on a double, including a child no kill
/// can end, which no real process can be made into.
/// </remarks>
internal interface IStillChild : IDisposable
{
    /// <summary>What the utility writes as its still.</summary>
    Stream Output { get; }

    /// <summary>What the utility writes as its errors.</summary>
    Stream Errors { get; }

    /// <summary>Whether the utility has ended.</summary>
    bool HasExited { get; }

    /// <summary>The utility's exit code, once it has ended.</summary>
    int ExitCode { get; }

    /// <summary>Waits until the utility has ended, or the wait is called off.</summary>
    Task WaitForExitAsync(CancellationToken cancellationToken);

    /// <summary>Kills the utility and anything it started, at once, with no grace.</summary>
    void Kill();
}
