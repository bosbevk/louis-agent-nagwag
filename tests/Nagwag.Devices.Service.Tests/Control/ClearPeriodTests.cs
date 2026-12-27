using Nagwag.Devices.Service.Control;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// Recovery's clear period is one of the controller's own tasks: its end brings Watching, a change of state or the
/// service's stop ends it with no failure, and a clock that can't make it fails the controller at once, even while
/// the controller waits for its next input.
/// </summary>
public class ClearPeriodTests
{
    /// <summary>The clear period, the settings' default.</summary>
    private static readonly TimeSpan ClearPeriod = new ControllerOptions().ClearPeriod;

    /// <summary>When the clear period ends, the camera goes back to Watching.</summary>
    [Test]
    public async Task TheClearPeriodsEnd_BringsWatching()
    {
        await using var rig = new ControllerRig();
        await ToRecoveryAsync(rig);

        var clearing = await rig.PassTimeUntilAsync(Watching, ClearPeriod * 2);

        Assert.That(clearing,
            Is.InRange(ClearPeriod - TimeSpan.FromSeconds(0.5), ClearPeriod + TimeSpan.FromSeconds(1)));
    }

    /// <summary>
    /// Someone sensed again in Recovery ends its clear period with the state: the camera stays in Detection past the
    /// period's end, and the controller runs on.
    /// </summary>
    [Test]
    public async Task ANewState_EndsTheClearPeriod_WithNoFailure()
    {
        await using var rig = new ControllerRig();
        await ToRecoveryAsync(rig);
        await rig.SenseUntilAsync(Radar(4), Detection);

        await rig.ReadForAsync(Radar(4), ClearPeriod + TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(rig.States.Current, Is.EqualTo(Detection));
            Assert.That(rig.Running!.IsCompleted, Is.False);
        });
    }

    /// <summary>The service's stop in Recovery ends the clear period and the controller, with no failure.</summary>
    [Test]
    public async Task TheServicesStop_EndsTheClearPeriod_WithNoFailure()
    {
        var rig = new ControllerRig();
        await ToRecoveryAsync(rig);

        await rig.DisposeAsync();

        Assert.That(rig.Running!.Status, Is.EqualTo(TaskStatus.RanToCompletion));
    }

    /// <summary>A clock that can't make the clear period fails the controller, with the clock's own failure.</summary>
    [Test]
    public async Task AClockThatCantMakeTheClearPeriod_FailsTheController()
    {
        var clock = new BrokenClock(ClearPeriod);
        await using var rig = new ControllerRig(clock);
        await ToRecoveryAsync(rig);

        await rig.PassTimeUntilAsync(() => rig.Running!.IsFaulted, "The controller's failure", ClearPeriod);

        Assert.That(rig.Running!.Exception!.InnerExceptions, Is.EqualTo(new[] { clock.Failure }));
    }

    /// <summary>
    /// The clear period's failure is seen while the controller waits for its next input: the clock stands still and
    /// nothing more is written, and the controller fails all the same.
    /// </summary>
    [Test]
    public async Task TheClearPeriodsFailure_IsSeen_WhileTheControllerWaitsForInput()
    {
        var clock = new BrokenClock(ClearPeriod);
        await using var rig = new ControllerRig(clock);
        await ToRecoveryAsync(rig);

        await UntilAsync(() => rig.Running!.IsFaulted, "The controller's failure");

        Assert.That(rig.Running!.IsFaulted, Is.True);
    }

    /// <summary>Watching, then someone sensed, then nobody for the window, which ends Detection in Recovery.</summary>
    private static async Task ToRecoveryAsync(ControllerRig rig)
    {
        await rig.StartWatchingAsync();
        await rig.SenseUntilAsync(Radar(4), Detection);
        await rig.SenseUntilAsync(Nobody(), Recovery);
    }
}
