using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Emulators.Tests.Presence.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Presence.Contract;

/// <summary>
/// The contract of the heat sensor's new movements, held by the pretend presence sensor and by the real driver over
/// the pretend lines.
/// </summary>
[TestFixture(typeof(PretendEmptyRoomRig))]
[TestFixture(typeof(PresenceSensorDriverEmptyRoomRig))]
public sealed class PresenceMovementContractTests<TRig> where TRig : IPresenceMovementRig, new()
{
    /// <summary>The sensor of a new rig passes this check, and the rig is let go after it.</summary>
    [TestCaseSource(typeof(PresenceMovementContract), nameof(PresenceMovementContract.Cases))]
    public async Task Holds(Func<IPresenceMovementRig, Task> check)
    {
        await using var rig = new TRig();

        await check(rig);
    }
}
