using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// What every camera keeps once its module stops giving frames: a capture and a scene read each fail naming the
/// module, for the reason its health gives, and never answer a picture or a guess. It runs only on a rig that can
/// stop the module.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class CameraFaultContract<TRig> where TRig : ICameraFaultRig, new()
{
    /// <summary>
    /// How long a capture or a scene read may take: the start's qualification deadline, which takes one.
    /// </summary>
    private static readonly TimeSpan CaptureWait = TimeSpan.FromSeconds(10);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>With its module failed, a capture fails naming the module, for the reason its health says.</summary>
    [Test]
    public async Task WithItsModuleFailed_ACaptureFailsNamingTheModule_AsItsHealthSays()
    {
        await using var rig = new TRig();
        rig.FailModule();

        var failure = Assert.ThrowsAsync<PartFailedException>(() =>
            rig.Camera.CaptureAsync(CancellationToken.None).WaitAsync(CaptureWait));
        var module = await ModuleHealthOf(rig);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.CameraModule));
            Assert.That(failure?.Reason, Is.EqualTo(module.Reason));
            Assert.That(module.Condition, Is.Not.EqualTo(PartCondition.Ok));
        });
    }

    /// <summary>
    /// With its module failed, a scene read fails the same way, rather than answering that it can't judge.
    /// </summary>
    [Test]
    public async Task WithItsModuleFailed_ASceneReadFailsTheSameWay()
    {
        await using var rig = new TRig();
        rig.FailModule();

        var failure = Assert.ThrowsAsync<PartFailedException>(() =>
            rig.Camera.ReadSceneLightAsync(CancellationToken.None).WaitAsync(CaptureWait));
        var module = await ModuleHealthOf(rig);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.CameraModule));
            Assert.That(failure?.Reason, Is.EqualTo(module.Reason));
            Assert.That(module.Condition, Is.Not.EqualTo(PartCondition.Ok));
        });
    }

    /// <summary>What the camera's health says of its module now.</summary>
    private static async Task<PartHealth> ModuleHealthOf(TRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        return health.Single(part => part.Part == DevicePart.CameraModule);
    }
}
