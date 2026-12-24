using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Contract.Testing.Camera.Rigs;

/// <summary>
/// A mount with a head that turns, set up on a bench for the contract's tests, with its head made to fail or lose
/// where it is. A camera with a fixed head has no such rig.
/// </summary>
public interface IAimMountRig : IAsyncDisposable
{
    /// <summary>The mount under test, seen only through the contract.</summary>
    IAimMount Mount { get; }

    /// <summary>Where the mount's head rests as the test begins.</summary>
    AimAngles Resting { get; }

    /// <summary>Makes the head fail from now on, so it can't turn.</summary>
    void FailHead();

    /// <summary>Makes the head lose where it is from now on, so it can't say where it stopped.</summary>
    void LoseHeadPosition();
}
