using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut;

/// <summary>
/// A refresh over health checks held to their deadline: every driver is asked side by side, so one hung check ends at
/// the deadline with its parts as they stood, unseen, while every other driver is answered in the same refresh, and a
/// driver whose check is still overdue isn't asked again until it ends.
/// </summary>
public class BoundedHealthCheckTests
{
    /// <summary>The deadline each check is given, the settings' default.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    /// <summary>The smallest step the clock can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A short real wait, in which a refresh that should end has ended.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    private FakeTimeProvider _clock = null!;
    private RecordingLogger<OverdueCalls> _overdueLog = null!;
    private HangingDriver _camera = null!;
    private HangingDriver _presence = null!;
    private HangingDriver _speaker = null!;
    private HealthRegister _register = null!;

    /// <summary>
    /// A camera with every part but its thermal sensor, each driver's check bounded on a clock the test moves, and the
    /// calls' log kept.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _overdueLog = new RecordingLogger<OverdueCalls>();
        var overdue = new OverdueCalls(_clock, _overdueLog);
        _camera = new HangingDriver(DevicePart.CameraModule, DevicePart.HeadPosition);
        _presence = new HangingDriver(DevicePart.Radar, DevicePart.HeatSensor);
        _speaker = new HangingDriver(DevicePart.Speaker);
        HealthRegister.Source[] sources =
        [
            .. new[] { _camera, new HangingDriver(DevicePart.FrameStore), _presence, _speaker }
                .Select(driver => new HealthRegister.Source(
                    new BoundedHealthCheck(driver, driver.Parts, overdue, Deadline), driver.Parts))
        ];
        _register = new HealthRegister(DeviceProfile.Camera, sources, new RecordingLogger<HealthRegister>());
    }

    /// <summary>Lets go of every check a test left held.</summary>
    [TearDown]
    public void TearDown()
    {
        _camera.Checks.LetGo();
        _presence.Checks.LetGo();
        _speaker.Checks.LetGo();
    }

    /// <summary>
    /// One driver's hung check ends the refresh at the deadline and not a tick before, its parts as they stood and
    /// unseen, and every other driver is answered in the same refresh. The hung one holds both presence sensors, so the
    /// device waits meanwhile.
    /// </summary>
    [Test]
    public async Task AHungCheck_EndsAtTheDeadline_AndEveryOtherDriverIsAnswered()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _presence.Checks.Hold();

        var refresh = _register.RefreshAsync(CancellationToken.None);
        _clock.Advance(Deadline - Tick);
        await Task.Delay(Moment);
        var stillWaiting = !refresh.IsCompleted;
        _clock.Advance(Tick);
        var ended = await Task.WhenAny(refresh, Task.Delay(Patience)) == refresh;

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True);
            Assert.That(ended, Is.True);
            Assert.That(HealthOf(DevicePart.Radar), Is.EqualTo(PartHealth.Ok(DevicePart.Radar)));
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Radar, HeatSensor"]));
            Assert.That(_camera.Checks.Reached, Is.EqualTo(2));
            Assert.That(_speaker.Checks.Reached, Is.EqualTo(2));
            Assert.That(_register.Readiness, Is.EqualTo(Readiness.Waiting));
        });
    }

    /// <summary>Two hung drivers end the refresh at one deadline, not two, since they are asked side by side.</summary>
    [Test]
    public async Task TwoHungDrivers_EndTheRefreshAtOneDeadline()
    {
        _presence.Checks.Hold();
        _speaker.Checks.Hold();

        var refresh = _register.RefreshAsync(CancellationToken.None);
        await PastTheDeadlineAsync();
        var ended = await Task.WhenAny(refresh, Task.Delay(Moment)) == refresh;

        Assert.Multiple(() =>
        {
            Assert.That(ended, Is.True, "The refresh waited for a second deadline.");
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Radar, HeatSensor, Speaker"]));
        });
    }

    /// <summary>
    /// The abandoned check's late answer changes nothing: its parts stay unseen until a check answers.
    /// </summary>
    [Test]
    public async Task TheAbandonedChecksLateAnswer_ChangesNothing()
    {
        await HungRefreshAsync();

        _presence.Checks.LetGo();
        await UntilAsync(() => _overdueLog.Lines.Count == 2, "The overdue check's end");

        Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Radar, HeatSensor"]));
    }

    /// <summary>
    /// The next refresh doesn't ask a driver whose check is still overdue, and ends at once; once that check has
    /// ended, the next refresh asks it again, and its parts are seen.
    /// </summary>
    [Test]
    public async Task ADriverStillOverdue_IsNotAskedAgain_UntilItsCheckEnds()
    {
        await HungRefreshAsync();
        var asked = _presence.Checks.Reached;

        var whileOverdue = _register.RefreshAsync(CancellationToken.None);
        var endedAtOnce = await Task.WhenAny(whileOverdue, Task.Delay(Moment)) == whileOverdue;
        var askedWhileOverdue = _presence.Checks.Reached;
        _presence.Checks.LetGo();
        await UntilAsync(() => _overdueLog.Lines.Count == 2, "The overdue check's end");
        await _register.RefreshAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(endedAtOnce, Is.True);
            Assert.That(askedWhileOverdue, Is.EqualTo(asked));
            Assert.That(_presence.Checks.Reached, Is.EqualTo(asked + 1));
            Assert.That(Unseen(), Is.Empty);
        });
    }

    /// <summary>A refresh whose presence check hangs, run past its deadline.</summary>
    private async Task HungRefreshAsync()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _presence.Checks.Hold();
        var refresh = _register.RefreshAsync(CancellationToken.None);
        // The check runs on a thread of its own, so the clock moves only once it has reached the driver.
        await UntilAsync(() => _presence.Checks.Reached == 2, "The held check");
        await PastTheDeadlineAsync();
        await refresh.WaitAsync(Patience);
    }

    /// <summary>
    /// Moves the clock to a tick short of the deadline, lets the checks that answer do so in real time, then moves it
    /// past: each check runs on a thread of its own, so a deadline passed at once could catch one still answering.
    /// </summary>
    private async Task PastTheDeadlineAsync()
    {
        _clock.Advance(Deadline - Tick);
        await Task.Delay(Moment);
        _clock.Advance(Tick);
    }

    /// <summary>Each way of watching that fails now, as its kind and its parts in words.</summary>
    private string[] Unseen() =>
    [
        .. _register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];

    /// <summary>How this part stands in the register now.</summary>
    private PartHealth HealthOf(DevicePart part) => _register.Parts.Single(health => health.Part == part);

    /// <summary>Waits, in real time, until this holds.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
