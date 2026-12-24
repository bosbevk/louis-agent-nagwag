using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// The contract of a mount with a head that turns, held by the pretend camera and by the head's real driver over
/// pretend motors.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(HeadDriverRig))]
public sealed class AimMountContractTests<TRig> where TRig : IAimMountRig, new()
{
    /// <summary>How long making a rig may take, in real time: more than any rig itself waits for its head.</summary>
    private static readonly TimeSpan RigWait = TimeSpan.FromSeconds(15);

    /// <summary>The mount of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(AimMountContract), nameof(AimMountContract.Cases))]
    public async Task Holds(Func<IAimMountRig, Task> check)
    {
        await using var rig = await NewRigAsync();

        await check(rig);
    }

    /// <summary>A new rig, or a failed test when it is never ready, so no test hangs without a name.</summary>
    private static Task<TRig> NewRigAsync() => Task.Run(() => new TRig()).WaitAsync(RigWait);
}
