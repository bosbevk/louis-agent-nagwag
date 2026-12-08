using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Work;

/// <summary>
/// In Recovery the controller holds the view for its observe time, three seconds, then turns the head back to straight
/// ahead; someone sensed before then brings Detection, and the head stays where it was.
/// </summary>
public class RecoveryReturnTests
{
    /// <summary>How long a test lets pass while it waits for one step of the sweep: a dwell, with room.</summary>
    private static readonly TimeSpan AStep = TimeSpan.FromSeconds(5);

    /// <summary>Recovery holds the view for three seconds, then the head faces straight ahead again.</summary>
    [Test]
    public async Task Recovery_HoldsTheViewForItsObserveTime_ThenTurnsBackToStraightAhead()
    {
        await using var rig = new ControllerRig();
        await RecoveryFacingFiveAsync(rig);

        var held = await rig.PassTimeUntilAsync(() => rig.Camera.Aim == AimAngles.Home, "The return", AStep);

        Assert.Multiple(() =>
        {
            Assert.That(held, Is.InRange(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3.5)));
            Assert.That(rig.States.Current, Is.EqualTo(Recovery));
        });
    }

    /// <summary>A head Recovery finds at pan 20 and tilt -5 goes home in one aim, both axes together.</summary>
    [Test]
    public async Task Recovery_ReturnsHomeOnBothAxes_InOneAim()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.LetGo();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Aim == new AimAngles(5, 0), "The first turn", AStep);
        await rig.SenseUntilAsync(Radar(4), Detection);
        camera.Place(new AimAngles(20, -5));
        var before = camera.Asked;

        await rig.SenseUntilAsync(Nobody(), Recovery);
        await rig.PassTimeUntilAsync(() => camera.Asked > before, "The return", AStep);

        Assert.Multiple(() =>
        {
            Assert.That(camera.AimsAsked.Skip(before), Is.EqualTo(new[] { AimAngles.Home }));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>Someone sensed during the observe time brings Detection, and the head never turns back.</summary>
    [Test]
    public async Task PresenceDuringTheObserveTime_ReachesDetection_AndTheHeadStays()
    {
        await using var rig = new ControllerRig();
        await RecoveryFacingFiveAsync(rig);

        await rig.SenseUntilAsync(Radar(4), Detection);
        await rig.PassTimeAsync(TimeSpan.FromSeconds(10));

        Assert.That(rig.Camera.Aim, Is.EqualTo(new AimAngles(5, 0)));
    }

    /// <summary>
    /// Watches until the sweep's first turn faces 5, then senses someone who leaves before being accepted, which
    /// brings Recovery with the head still at 5.
    /// </summary>
    private static async Task RecoveryFacingFiveAsync(ControllerRig rig)
    {
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => rig.Camera.Aim == new AimAngles(5, 0), "The first turn", AStep);
        await rig.SenseUntilAsync(Radar(4), Detection);
        await rig.SenseUntilAsync(Nobody(), Recovery);
        Assert.That(rig.Camera.Aim, Is.EqualTo(new AimAngles(5, 0)));
    }
}
