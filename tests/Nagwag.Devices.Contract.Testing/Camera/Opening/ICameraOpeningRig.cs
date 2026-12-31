using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;

namespace Nagwag.Devices.Contract.Testing.Camera.Opening;

/// <summary>
/// A camera at rest that can be held open, on a clock that only its test moves, with its module made to fail or to get
/// too warm.
/// </summary>
public interface ICameraOpeningRig : IAsyncDisposable
{
    /// <summary>How far apart the pictures of an open camera are.</summary>
    static TimeSpan Pace { get; } = TimeSpan.FromMilliseconds(500);

    /// <summary>The camera, for single photos and its health.</summary>
    ICamera Camera { get; }

    /// <summary>The same camera, to be held open.</summary>
    IStaysOpen Opener { get; }

    /// <summary>The clock the camera goes by.</summary>
    TimeProvider Clock { get; }

    /// <summary>How often it was opened since the rig was ready, single photos not counted.</summary>
    int Openings { get; }

    /// <summary>Whether the camera's program is there now.</summary>
    bool IsProgramThere { get; }

    /// <summary>
    /// Lets the time between two pictures go by, and comes back once the open camera has sent and handed over the one
    /// that is due then, or has closed.
    /// </summary>
    Task SendNextAsync();

    /// <summary>Lets this much time go by over a camera that isn't open.</summary>
    void Rest(TimeSpan time);

    /// <summary>Makes the camera module fail from now on.</summary>
    void FailModule();

    /// <summary>Makes the camera too warm to stay open from now on, though it may still take single photos.</summary>
    void WarmUp();
}
