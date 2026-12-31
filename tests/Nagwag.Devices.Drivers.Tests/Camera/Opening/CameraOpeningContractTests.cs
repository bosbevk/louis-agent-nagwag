using Nagwag.Devices.Contract.Testing.Camera.Opening;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>What an open camera keeps, held by the camera's driver as it is by the pretend camera.</summary>
public sealed class CameraOpeningContractTests
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(CameraOpeningContract), nameof(CameraOpeningContract.Cases))]
    public async Task Holds(Func<ICameraOpeningRig, Task> check)
    {
        await using var rig = await OpeningDriverRig.RestedAsync();

        await check(rig);
    }
}
