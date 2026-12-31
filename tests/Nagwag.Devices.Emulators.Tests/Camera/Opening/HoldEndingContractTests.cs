using Nagwag.Devices.Contract.Testing.Camera.Opening;

namespace Nagwag.Devices.Emulators.Tests.Camera.Opening;

/// <summary>How a hold on an open camera ends, held by the pretend camera, with its motors and without.</summary>
public sealed class HoldEndingContractTests
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(HoldEndingContract), nameof(HoldEndingContract.Cases))]
    public async Task Holds(Func<ICameraOpeningRig, Task> check)
    {
        await using var turning = new OpeningPretendCameraRig(withMotors: true);
        await using var fixedInPlace = new OpeningPretendCameraRig(withMotors: false);

        await check(turning);
        await check(fixedInPlace);
    }
}
