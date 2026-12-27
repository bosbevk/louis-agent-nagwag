using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// The contract of a picture's focus, held by the pretend camera, with its motors and without, and by the real driver
/// over the pretend hardware.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(FixedPretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class CameraFocusContractTests<TRig> where TRig : ICameraFocusRig, new()
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(CameraFocusContract), nameof(CameraFocusContract.Cases))]
    public async Task Holds(Func<ICameraFocusRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
