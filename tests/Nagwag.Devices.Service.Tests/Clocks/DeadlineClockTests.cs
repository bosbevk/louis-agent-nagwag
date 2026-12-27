using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence.SensorOut;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>
/// Which deadlines a test's clock says are still kept: those of a call at work, and never one that .NET left behind
/// after its call had ended.
/// </summary>
[TestFixture]
internal sealed class DeadlineClockTests
{
    private static readonly TimeSpan Deadline = new PresenceOptions().ReadDeadline;

    /// <summary>
    /// .NET now and then never lets go of the timer of a wait whose call ended just as the wait began. The drive goes
    /// on past it, though the clock it holds still would never end that timer.
    /// </summary>
    [Test]
    public async Task ADeadlineLeftBehindByAnEndedWait_NeverHoldsTheDrive()
    {
        await using var drive = new SensorOutDrive();
        await drive.Rig.StartWatchingAsync();

        // As .NET leaves it: the timer holds its wait, the wait has ended, and nobody will ever let the timer go.
        drive.Rig.Clock.CreateTimer(_ => { }, Task.CompletedTask, Deadline, Timeout.InfiniteTimeSpan);

        var from = drive.Rig.Clock.GetUtcNow();
        await drive.QuietAsync(TimeSpan.FromSeconds(1));

        Assert.That(drive.Rig.Clock.GetUtcNow() - from, Is.EqualTo(TimeSpan.FromSeconds(1)));
    }

    /// <summary>A wait whose call is still at work keeps its deadline, however long, until the call ends.</summary>
    [Test]
    public async Task AWaitStillAtWork_KeepsItsDeadline_UntilItsCallEnds()
    {
        var clock = new DeadlineClock(ControllerRig.NineAtNight);
        var call = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var wait = call.Task.WaitAsync(Deadline, clock);

        // Asked twice, since the clock counts the time an ended wait is still kept from the first time it is asked.
        Assert.That(clock.Runs(Deadline), Is.True, "The call has begun.");
        Assert.That(() => clock.Runs(Deadline), Is.True.After(500), "The call is still at work.");

        call.SetResult();
        await wait;
        await ControllerRig.UntilAsync(() => !clock.Runs(Deadline), "The deadline's end");
    }
}
