using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Testing.Camera.Rigs;

/// <summary>
/// A camera set up on a bench for the contract's tests: the pretend camera, a real driver over a fake port, or the
/// real camera in front of a known scene. Each test lets its rig go, so whatever the camera holds is freed.
/// </summary>
public interface ICameraRig : IAsyncDisposable
{
    /// <summary>The camera under test, seen only through the contract.</summary>
    ICamera Camera { get; }

    /// <summary>The clock the camera stamps its pictures with.</summary>
    TimeProvider Clock { get; }

    /// <summary>How lit the scene in front of the camera is, so what a scene read must answer here.</summary>
    SceneLight JudgedScene { get; }

    /// <summary>
    /// The parts the camera must answer for, its module and its head's position unless its rig says otherwise.
    /// </summary>
    IReadOnlyList<DevicePart> Parts => ICamera.Parts;
}
