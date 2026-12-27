using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// The camera's contract, held by the pretend camera, with its motors and without, and by the real driver over the
/// pretend hardware.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(FixedPretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class CameraContractTests<TRig> where TRig : ICameraRig, new()
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(CameraContract), nameof(CameraContract.Cases))]
    public async Task Holds(Func<ICameraRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
