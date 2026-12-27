using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Tests.Presence.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Presence.Contract;

/// <summary>
/// The contract of a presence sensor with one broken sensor, held by the pretend presence sensor and by the real
/// driver over the pretend lines and radar.
/// </summary>
[TestFixture(typeof(PretendSomeoneThereRig))]
[TestFixture(typeof(PresenceSensorDriverSomeoneThereRig))]
public sealed class PresenceFaultContractTests<TRig> where TRig : IPresenceFaultRig, new()
{
    /// <summary>The sensor of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(PresenceFaultContract), nameof(PresenceFaultContract.Cases))]
    public async Task Holds(Func<IPresenceFaultRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
