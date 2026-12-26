using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// The real PIR and radar keep the presence sensor's contract, the same one their pretend twins keep, in each scene a
/// person sets on the bench. Anywhere else every case is Ignored, with nothing built.
/// </summary>
[TestFixture(typeof(BenchPresenceRig.BenchEmptyRoomRig))]
[TestFixture(typeof(BenchPresenceRig.BenchSomeoneThereRig))]
[TestFixture(typeof(BenchPresenceRig.BenchUnheardRadarRig))]
[Category("Integration")]
[Category("Bench")]
public sealed class BenchPresenceSensorContractTests<TRig> where TRig : class, IBenchRig, IPresenceRig, new()
{
    /// <summary>The sensors pass this check on a new rig, which is stopped after it.</summary>
    [TestCaseSource(typeof(PresenceSensorContract), nameof(PresenceSensorContract.Cases))]
    public Task Holds(Func<IPresenceRig, Task> check) => BenchCase.ForTheRun.RunAsync<TRig>((rig, _) => check(rig));
}
