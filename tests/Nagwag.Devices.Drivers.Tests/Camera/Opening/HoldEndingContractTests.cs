using Nagwag.Devices.Contract.Testing.Camera.Opening;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>How a hold on an open camera ends, held by the camera's driver as it is by the pretend camera.</summary>
public sealed class HoldEndingContractTests
{
    /// <summary>The camera of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(HoldEndingContract), nameof(HoldEndingContract.Cases))]
    public async Task Holds(Func<ICameraOpeningRig, Task> check)
    {
        await using var rig = await OpeningDriverRig.RestedAsync();

        await check(rig);
    }
}
