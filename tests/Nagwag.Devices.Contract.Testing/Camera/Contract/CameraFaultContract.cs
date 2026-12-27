using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every camera keeps once its module stops giving frames: a capture, and a scene read after one, each fail naming
/// the module, for the reason its health gives, and never answer a picture or a guess. Each check stops the module of
/// its rig, which whoever runs it makes and lets go.
/// </summary>
public static class CameraFaultContract
{
    /// <summary>
    /// How long a capture or a scene read may take: the device's own deadline for one, by default.
    /// </summary>
    private static readonly TimeSpan CaptureWait = TimeSpan.FromSeconds(10);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>Every check a camera with a failed module must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ICameraFaultRig, Task>>(WithItsModuleFailed_ACaptureFailsNamingTheModule_AsItsHealthSays)
            .SetName(nameof(WithItsModuleFailed_ACaptureFailsNamingTheModule_AsItsHealthSays)),
        new TestCaseData<Func<ICameraFaultRig, Task>>(OnceACaptureMetTheFailedModule_ASceneReadFailsTheSameWay)
            .SetName(nameof(OnceACaptureMetTheFailedModule_ASceneReadFailsTheSameWay))
    ];

    /// <summary>With its module failed, a capture fails naming the module, for the reason its health says.</summary>
    public static async Task WithItsModuleFailed_ACaptureFailsNamingTheModule_AsItsHealthSays(ICameraFaultRig rig)
    {
        rig.FailModule();

        var failure = Assert.ThrowsAsync<PartFailedException>(() =>
            rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(CaptureWait));
        var module = await ModuleHealthOf(rig);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.CameraModule));
            Assert.That(failure?.Reason, Is.EqualTo(module.Reason));
            Assert.That(module.Condition, Is.Not.EqualTo(PartCondition.Ok));
        });
    }

    /// <summary>
    /// The module fails, a capture meets it, and from then on a scene read fails the same way, rather than answering
    /// that it can't judge. A camera that takes no picture for a read can't know of the failure before that.
    /// </summary>
    public static async Task OnceACaptureMetTheFailedModule_ASceneReadFailsTheSameWay(ICameraFaultRig rig)
    {
        rig.FailModule();
        Assert.ThrowsAsync<PartFailedException>(() =>
            rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(CaptureWait));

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
    private static async Task<PartHealth> ModuleHealthOf(ICameraFaultRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        return health.Single(part => part.Part == DevicePart.CameraModule);
    }
}
