namespace Nagwag.Devices.Contract.Testing.Camera.Rigs;

/// <summary>
/// A camera rig that can make its module stop giving frames, so the contract can see how the camera says so. A rig
/// that can't, such as the real camera on the bench, is only an <see cref="ICameraRig"/>.
/// </summary>
public interface ICameraFaultRig : ICameraRig
{
    /// <summary>Makes the camera module stop giving frames from now on.</summary>
    void FailModule();
}
