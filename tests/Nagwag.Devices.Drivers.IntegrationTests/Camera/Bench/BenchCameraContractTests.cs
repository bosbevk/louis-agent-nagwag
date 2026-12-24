using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench;

/// <summary>
/// The real camera keeps the camera's contract, the same one its pretend twin keeps. Anywhere but on the bench every
/// case is Ignored, with nothing built.
/// </summary>
// The two other contracts of a camera don't run here: nobody can make a real module fail on cue, and its head has no
// motor to aim. A run's README lists both as Not run, with that reason.
[TestFixture(typeof(BenchCameraRig))]
[Category("Integration")]
[Category("Bench")]
public sealed class BenchCameraContractTests<TRig> where TRig : class, IBenchRig, ICameraRig, new()
{
    /// <summary>The camera passes this check on a new rig, which is stopped after it.</summary>
    [TestCaseSource(typeof(CameraContract), nameof(CameraContract.Cases))]
    public Task Holds(Func<ICameraRig, Task> check) => BenchCase.ForTheRun.RunAsync<TRig>((rig, _) => check(rig));
}
