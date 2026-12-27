using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// The contract of a camera without motors, held by the pretend camera made without them and by the real camera's
/// driver over the pretend camera hardware.
/// </summary>
[TestFixture(typeof(FixedPretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class FixedCameraContractTests<TRig> where TRig : ICameraRig, new()
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(FixedCameraContract), nameof(FixedCameraContract.Cases))]
    public async Task Holds(Func<ICameraRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
