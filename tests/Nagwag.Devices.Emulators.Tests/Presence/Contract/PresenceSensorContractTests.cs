using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Tests.Presence.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Presence.Contract;

/// <summary>
/// The pretend presence sensor and the real driver over the pretend lines and radar both keep the presence sensor's
/// contract, each in the scenes its rigs set.
/// </summary>
[TestFixture(typeof(PretendEmptyRoomRig))]
[TestFixture(typeof(PretendSomeoneThereRig))]
[TestFixture(typeof(PresenceSensorDriverUnheardRadarRig))]
[TestFixture(typeof(PresenceSensorDriverEmptyRoomRig))]
[TestFixture(typeof(PresenceSensorDriverSomeoneThereRig))]
public sealed class PresenceSensorContractTests<TRig> where TRig : IPresenceRig, new()
{
    /// <summary>The sensor of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(PresenceSensorContract), nameof(PresenceSensorContract.Cases))]
    public async Task Holds(Func<IPresenceRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
