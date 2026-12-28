using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;
using Nagwag.Devices.Service.Tests.Health.TimedOut;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A driver's call through PartCalls: a hardware fault for a part of the call marks it down at once with the fault's
/// code, logs it once with the driver's words cleaned, and still reaches the caller; a cancellation or a refused
/// argument marks nothing down, and a fault named for another part marks nothing down and reaches the caller as a
/// misnamed fault.
/// </summary>
public class PartCallsTests
{
    /// <summary>The parts a camera's capture concerns.</summary>
    private static readonly DevicePart[] Capture = [DevicePart.CameraModule];

    /// <summary>A driver's words that would name a path and forge a line of the log.</summary>
    private const string Leaky = "lost /dev/video0 on camera-07\r\nfail: forged line\e[2J";

    /// <summary>The deadline a test's read is given.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(1);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private PretendCamera _camera = null!;
    private HealthRegister _register = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private FakeTimeProvider _clock = null!;
    private RecordingLogger<OverdueCalls> _overdueLog = null!;
    private OverdueCalls _overdue = null!;
    private PartCalls _calls = null!;
    private DriverHold _hold = null!;

    /// <summary>
    /// A register for a complete camera, every part unchecked, its log kept, since the register logs what it marks
    /// down, and its calls.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera();
        DevicePart[] others =
        [
            DevicePart.FrameStore, DevicePart.Radar, DevicePart.HeatSensor, DevicePart.ThermalSensor, DevicePart.Speaker
        ];
        HealthRegister.Source[] complete =
        [
            new(_camera, [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(new CountingHealthDriver(others), others)
        ];
        _log = new RecordingLogger<HealthRegister>();
        _register = new HealthRegister(DeviceProfile.Camera, complete, _log);
        _clock = new FakeTimeProvider();
        _overdueLog = new RecordingLogger<OverdueCalls>();
        _overdue = new OverdueCalls(_clock, _overdueLog);
        _calls = new PartCalls(_register, _overdue, camera: null);
        _hold = new DriverHold();
    }

    /// <summary>Lets go of any read a test left held.</summary>
    [TearDown]
    public void TearDown() => _hold.LetGo();

    /// <summary>
    /// A presence read that runs past its deadline marks the radar and the heat sensor down as timed out.
    /// </summary>
    [Test]
    public async Task AnOverdueRead_MarksBothSensorsDown_AsTimedOut()
    {
        var thrown = await OverdueReadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.TypeOf<DriverTimedOutException>());
            Assert.That(_register.Parts.Single(health => health.Part == DevicePart.Radar),
                Is.EqualTo(new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.DriverTimedOut)));
            Assert.That(_register.Parts.Single(health => health.Part == DevicePart.HeatSensor),
                Is.EqualTo(new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable,
                    PartReason.DriverTimedOut)));
        });
    }

    /// <summary>
    /// Timed out is no hold: once the overdue read has ended, a health check that answers ok makes both sensors ok
    /// again.
    /// </summary>
    [Test]
    public async Task OnceTheReadEnds_ACheckAnsweringOk_MakesThemOkAgain()
    {
        await OverdueReadAsync();
        var downBefore = ReasonOf(DevicePart.Radar);

        _hold.LetGo();
        await UntilAsync(() => _overdueLog.Lines.Count == 2, "The overdue read's end");
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(downBefore, Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(ReasonOf(DevicePart.Radar), Is.Null);
            Assert.That(ReasonOf(DevicePart.HeatSensor), Is.Null);
        });
    }

    /// <summary>A read refused while an earlier one is still overdue marks both sensors down too.</summary>
    [Test]
    public async Task ARefusedRead_MarksThemDownToo()
    {
        await OverdueReadAsync();
        await _register.RefreshAsync(CancellationToken.None);
        var okBetween = ReasonOf(DevicePart.Radar) is null;

        var refused = await FailureOfAsync(_calls.RunAsync(IPresenceSensor.Parts, _ => Task.FromResult(1),
            Deadline, CallerRelease.OnCancellation, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(okBetween, Is.True);
            Assert.That(refused, Is.TypeOf<DriverTimedOutException>());
            Assert.That(ReasonOf(DevicePart.Radar), Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(ReasonOf(DevicePart.HeatSensor), Is.EqualTo(PartReason.DriverTimedOut));
        });
    }

    /// <summary>
    /// The camera hears of a missed deadline before its part is marked down, so a health check that comes after the
    /// mark finds a driver that knows already.
    /// </summary>
    [Test]
    public async Task ACallPastItsDeadline_IsToldBeforeItsPartIsMarked()
    {
        var camera = new ToldCamera(() => ReasonOf(DevicePart.CameraModule));
        var calls = new PartCalls(_register, _overdue, camera);
        _hold.Hold();
        var capture = calls.RunAsync(Capture, _ => _hold.PassAsync(), Deadline, CallerRelease.WhenTheCallEnds,
            CancellationToken.None);
        _clock.Advance(Deadline);
        var failure = await FailureOfAsync(capture);

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.TypeOf<DriverTimedOutException>());
            Assert.That(camera.HeldWhenTold, Is.EqualTo(new PartReason?[] { PartReason.NotCheckedYet }));
            Assert.That(camera.PartsTold, Is.EqualTo(Capture));
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.DriverTimedOut));
        });
    }

    /// <summary>
    /// The camera hears nothing of a call its caller gave up on, since that says nothing about the camera.
    /// </summary>
    [Test]
    public async Task ACallItsCallerGaveUpOn_IsNotTold([Values] CallerRelease release)
    {
        var camera = new ToldCamera(() => ReasonOf(DevicePart.CameraModule));
        var calls = new PartCalls(_register, _overdue, camera);
        using var leaving = new CancellationTokenSource();
        var capture = calls.RunAsync(Capture, token => Task.Delay(Timeout.Infinite, token), Deadline, release,
            leaving.Token);
        await leaving.CancelAsync();
        var failure = await FailureOfAsync(capture);

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.InstanceOf<OperationCanceledException>());
            Assert.That(camera.PartsTold, Is.Empty);
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.NotCheckedYet));
        });
    }

    /// <summary>
    /// A fault the driver gives after its caller left still marks its part down: it is never lost because nobody
    /// waits for the answer, and the other sensor is left as it was.
    /// </summary>
    [Test]
    public async Task AFaultAfterTheCallerLeft_StillMarksItsPartDown()
    {
        _hold.Hold();
        using var leaving = new CancellationTokenSource();
        var reading = _calls.RunAsync(IPresenceSensor.Parts, async _ =>
        {
            await _hold.PassAsync();
            return 1;
        }, Deadline, CallerRelease.OnCancellation, leaving.Token);
        await UntilAsync(() => _hold.Reached == 1, "The read reaching the driver");
        await leaving.CancelAsync();
        var left = await FailureOfAsync(reading);

        _hold.LetGo(new PartFailedException(DevicePart.Radar, PartReason.NoResponse));
        await UntilAsync(() => ReasonOf(DevicePart.Radar) == PartReason.NoResponse, "The radar's mark-down");

        Assert.Multiple(() =>
        {
            Assert.That(left, Is.InstanceOf<OperationCanceledException>());
            Assert.That(ConditionOf(DevicePart.Radar), Is.EqualTo(PartCondition.Unavailable));
            Assert.That(ReasonOf(DevicePart.HeatSensor), Is.EqualTo(PartReason.NotCheckedYet));
        });
    }

    /// <summary>
    /// A call without a deadline never meets the fence: the lights' inhibit runs while the lights' health check is
    /// overdue.
    /// </summary>
    [Test]
    public async Task ACallWithoutADeadline_RunsTheInhibit_WhileTheLightsHaveAnOverdueCheck()
    {
        var lights = new HeldLights(held: false) { CheckHangs = true };
        var bounded = new BoundedHealthCheck(lights, [DevicePart.InfraredLights], _overdue, Deadline);
        var check = bounded.CheckHealthAsync(CancellationToken.None);
        _clock.Advance(Deadline);
        var checkFailure = await FailureOfAsync(check);

        await new LightsInhibit(lights, _calls, _clock).AssertAsync().WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(checkFailure, Is.TypeOf<DriverTimedOutException>());
            Assert.That(lights.Asked, Does.Contain("inhibit"));
        });
    }

    /// <summary>A call that works gives back what the driver answered, and leaves the part as it was.</summary>
    [Test]
    public async Task ACallThatWorks_AnswersWhatTheDriverAnswered()
    {
        var answer = await _calls.RunAsync(Capture, _ => Task.FromResult(42), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Is.EqualTo(42));
            Assert.That(ConditionOf(DevicePart.CameraModule), Is.EqualTo(PartCondition.Unavailable));
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.NotCheckedYet));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A hardware fault for the call's part marks that part down at once with the fault's code, and the caller still
    /// sees it.
    /// </summary>
    [Test]
    public void AFaultForThePartOfTheCall_MarksItDown_AndReachesTheCaller()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.NoResponse);

        var thrown = Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(fault));
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.NoResponse));
            Assert.That(_register.Readiness, Is.EqualTo(Readiness.Lost));
        });
    }

    /// <summary>
    /// A mark-down is logged once, as it changes the part, with the driver's words on one clean line; the same fault
    /// again changes nothing and logs nothing.
    /// </summary>
    [Test]
    public void AMarkDown_IsLoggedOnce_WithTheDriversWordsCleaned()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.NoResponse, Leaky);
        var saying = new PartMarkedDownSayingHoles("camera_module", "no_response", DiagnosticText.FromEnd(Leaky));

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));
        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(_log.Lines,
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(HealthMessage.PartMarkedDownSaying, saying))
                }));
            Assert.That(_log.Lines.Single().Item2, Does.Not.Contain("\r").And.Not.Contain("\n"));
        });
    }

    /// <summary>
    /// A driver that said a lot before it said why it failed has the why on the mark-down's line, not the chatter.
    /// </summary>
    [Test]
    public void AMarkDownWithLongWords_KeepsTheirEnd()
    {
        const string why = "ERROR: *** failed to start camera ***";
        var words = $"{string.Concat(Enumerable.Repeat("INFO: starting up\n", 20))}{why}\n";
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault, words);

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.That(_log.Lines.Single().Item2, Does.Contain(why));
    }

    /// <summary>A fault with no words of the driver's is logged with its code alone.</summary>
    [Test]
    public void AMarkDownWithNoWords_IsLoggedWithItsCodeAlone()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.Overheated);
        var down = new PartMarkedDownHoles("camera_module", "overheated");

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.That(_log.Lines,
            Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(HealthMessage.PartMarkedDown, down)) }));
    }

    /// <summary>A cancellation, and an argument the driver refused, are no fault: nothing is marked down.</summary>
    [Test]
    public void ACancellationOrARefusedArgument_MarksNothingDown()
    {
        var cancelled = new OperationCanceledException();
        var refused = new ArgumentOutOfRangeException();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(cancelled), CancellationToken.None));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(refused), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.NotCheckedYet));
            Assert.That(_register.Readiness, Is.EqualTo(Readiness.Waiting));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A fault named for a part the call doesn't hold marks nothing down and logs nothing in the register: it reaches
    /// the caller as the driver's broken word, carrying the fault inside it, and saying in its own words what it named.
    /// </summary>
    [Test]
    public void AFaultForAnotherPart_MarksNothingDown_AndReachesTheCallerAsAMisnamedFault()
    {
        var fault = new PartFailedException(DevicePart.HeadPosition, PartReason.PositionLost, Leaky);
        var mismatch = new FailedPartNotInCallHoles("head_position", "camera_module");

        var thrown = Assert.ThrowsAsync<MisnamedPartFaultException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(thrown?.InnerException, Is.SameAs(fault));
            Assert.That(thrown?.Message, Is.EqualTo(MessageText.Format(HealthMessage.FailedPartNotInCall, mismatch)));
            Assert.That(ReasonOf(DevicePart.HeadPosition), Is.EqualTo(PartReason.NotCheckedYet));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A fault for a part the call holds is the call's own, even when the part is already down for the same reason
    /// and nothing changes.
    /// </summary>
    [Test]
    public void AFaultForAPartAlreadyDown_IsStillTheCallsOwn()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.NoResponse);

        var first = _register.MarkDown(Capture, fault);
        var again = _register.MarkDown(Capture, fault);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(FaultOwnership.OwnedByCall));
            Assert.That(again, Is.EqualTo(FaultOwnership.OwnedByCall));
        });
    }

    /// <summary>A fault for a part the call doesn't hold is not the call's, and changes no part's health.</summary>
    [Test]
    public void AFaultForAPartNotInTheCall_IsNotTheCalls_AndChangesNothing()
    {
        var before = _register.Parts;

        var ownership = _register.MarkDown(Capture,
            new PartFailedException(DevicePart.HeadPosition, PartReason.PositionLost));

        Assert.Multiple(() =>
        {
            Assert.That(ownership, Is.EqualTo(FaultOwnership.NotInCall));
            Assert.That(_register.Parts, Is.EqualTo(before));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>A fault from a call that answers a value marks its part down too.</summary>
    [Test]
    public void AFaultFromACallWithAnAnswer_MarksItsPartDown()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, PartReason.NoResponse);

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException<int>(fault), CancellationToken.None));

        Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(PartReason.NoResponse));
    }

    /// <summary>How the register holds a part now.</summary>
    private PartCondition ConditionOf(DevicePart part) =>
        _register.Parts.Single(health => health.Part == part).Condition;

    /// <summary>Why the register holds a part as it does.</summary>
    private PartReason? ReasonOf(DevicePart part) => _register.Parts.Single(health => health.Part == part).Reason;

    /// <summary>A presence read the hold keeps, run past its deadline, and what its caller was given.</summary>
    private async Task<Exception?> OverdueReadAsync()
    {
        _hold.Hold();
        var reading = _calls.RunAsync(IPresenceSensor.Parts, async _ =>
        {
            await _hold.PassAsync();
            return 1;
        }, Deadline, CallerRelease.OnCancellation, CancellationToken.None);
        _clock.Advance(Deadline);
        return await FailureOfAsync(reading);
    }

    /// <summary>What the call failed with, waited for in real time, or nothing when it answered.</summary>
    private static async Task<Exception?> FailureOfAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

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

    /// <summary>
    /// A camera that owes no trial and only listens: each part it was told of, and how the register held its module
    /// just then.
    /// </summary>
    private sealed class ToldCamera(Func<PartReason?> held) : IProvesAgain
    {
        /// <summary>Every part it was told missed a deadline, in order.</summary>
        public List<DevicePart> PartsTold { get; } = [];

        /// <summary>Why the register held the module as it did, each time it was told.</summary>
        public List<PartReason?> HeldWhenTold { get; } = [];

        /// <summary>Never.</summary>
        public bool IsTrialDue => false;

        /// <summary>Does nothing, since none is due.</summary>
        public Task<bool> TakeTrialAsync(CancellationToken cancellationToken) => Task.FromResult(false);

        /// <summary>Keeps what it was told, and what the register held.</summary>
        public void KeepTimeout(IReadOnlyList<DevicePart> parts)
        {
            HeldWhenTold.Add(held());
            PartsTold.AddRange(parts);
        }
    }
}
