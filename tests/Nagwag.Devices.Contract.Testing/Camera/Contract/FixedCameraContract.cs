using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every camera without motors keeps, beside what every camera does: its reach says that it can't turn, it
/// answers for its module alone, and it refuses every aim, home too, without calling that a part's fault. Each check
/// runs on a rig of its own, which whoever runs it makes and lets go.
/// </summary>
public static class FixedCameraContract
{
    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>How long an aim may take to be refused: the device's own deadline for one, by default.</summary>
    private static readonly TimeSpan AimWait = TimeSpan.FromSeconds(5);

    /// <summary>An aim a camera with motors would take.</summary>
    private static readonly AimAngles Near = new(20, -10);

    /// <summary>An aim well past any reach a head could have.</summary>
    private static readonly AimAngles Far = new(400, 0);

    /// <summary>Every check a camera without motors must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ICameraRig, Task>>(AFixedCamera_AnswersForTheCameraOnly_AndRefusesToAim)
            .SetName(nameof(AFixedCamera_AnswersForTheCameraOnly_AndRefusesToAim)),
        new TestCaseData<Func<ICameraRig, Task>>(AimingHome_IsRefusedToo)
            .SetName(nameof(AimingHome_IsRefusedToo)),
        new TestCaseData<Func<ICameraRig, Task>>(AnAimAlreadyCancelled_Throws)
            .SetName(nameof(AnAimAlreadyCancelled_Throws))
    ];

    /// <summary>
    /// Its reach is fixed, and it faces home. An aim near home and one far off are refused the same way, it faces home
    /// still, and its health names its module alone, which is ok after them.
    /// </summary>
    public static Task AFixedCamera_AnswersForTheCameraOnly_AndRefusesToAim(ICameraRig rig) =>
        Assert.MultipleAsync(async () =>
        {
            Assert.That(rig.Camera.Reach.IsFixed, Is.True);
            await AssertRefusedAsync(rig, Near);
            await AssertRefusedAsync(rig, Far);
            Assert.That(rig.Camera.Aim, Is.EqualTo(AimAngles.Home));

            // Asked only now, so a refusal that marked the camera down shows.
            var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
            Assert.That(health, Is.EqualTo(ICamera.FixedParts.Select(PartHealth.Ok)));
        });

    /// <summary>A camera that faces home already still refuses to be aimed there: it never says it turned.</summary>
    public static Task AimingHome_IsRefusedToo(ICameraRig rig) => AssertRefusedAsync(rig, AimAngles.Home);

    /// <summary>An aim whose caller has already given up ends as a cancellation, as on any other camera.</summary>
    public static async Task AnAimAlreadyCancelled_Throws(ICameraRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        await Assert.ThatAsync(() => AimAsync(rig, Near, givenUp), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// Fails the test unless this aim is refused as something the camera can't do, never as a part's fault and never
    /// as an aim past a reach.
    /// </summary>
    private static Task AssertRefusedAsync(ICameraRig rig, AimAngles aim) =>
        Assert.ThatAsync(() => AimAsync(rig, aim, CancellationToken.None), Throws.TypeOf<NotSupportedException>());

    /// <summary>One aim, which fails the test when it never ends, so no test hangs without a name.</summary>
    private static Task AimAsync(ICameraRig rig, AimAngles aim, CancellationToken cancellationToken) =>
        rig.Camera.AimAtAsync(aim, cancellationToken).WaitAsync(AimWait, CancellationToken.None);
}
