using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// The contract of a camera whose module fails, held by the pretend camera, with its motors and without, and by the
/// real driver over the pretend hardware.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(FixedPretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class CameraFaultContractTests<TRig> where TRig : ICameraFaultRig, new()
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(CameraFaultContract), nameof(CameraFaultContract.Cases))]
    public async Task Holds(Func<ICameraFaultRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
