using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.HealthCheck;
using Nagwag.Devices.Service.Messages.HealthCheck.Holes;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A refresh asks each driver on its own: one whose check throws, answers for anything but exactly its own parts, or
/// says what only the device's setup says, leaves its own parts as they last stood, shown as unseen by the health
/// check, and every other driver is still asked. Its failure is logged once as it starts and once as it ends, only a
/// driver's newest check counts, and the drivers the register is given must each answer for parts of their own.
/// </summary>
public class HealthRefreshTests
{
    /// <summary>A driver's words that would name a path and forge a line of the log.</summary>
    private const string Leaky = "lost /dev/video0 on camera-07\r\nfail: forged line\e[2J";

    /// <summary>The camera's two parts, which its driver answers for.</summary>
    private static readonly DevicePart[] CameraParts = [DevicePart.CameraModule, DevicePart.HeadPosition];

    /// <summary>Every part the tests' register is given, by the camera's driver and the others alike.</summary>
    private static readonly DevicePart[] FittedParts =
    [
        DevicePart.CameraModule, DevicePart.HeadPosition, DevicePart.FrameStore, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.Speaker
    ];

    /// <summary>The camera's two parts, each answered ok.</summary>
    private static readonly PartHealth[] CameraOk = [.. CameraParts.Select(PartHealth.Ok)];

    private FailingHealthDriver _camera = null!;
    private FailingHealthDriver _speaker = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private HealthRegister _register = null!;

    /// <summary>
    /// A register for a camera with every part but its thermal sensor, each driver answering ok, and its log kept.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new FailingHealthDriver(CameraParts);
        _speaker = new FailingHealthDriver(DevicePart.Speaker);
        _log = new RecordingLogger<HealthRegister>();
        _register = new HealthRegister(DeviceProfile.Camera, SourcesOf(_camera, _speaker), _log);
    }

    /// <summary>
    /// A driver whose check throws leaves its parts' last health as it stood, shows them unseen by the health check,
    /// and the other drivers are still asked, so the camera stays ready.
    /// </summary>
    [Test]
    public async Task ADriverThatThrows_LeavesItsPartsAsTheyStood_UnseenByTheCheck()
    {
        await _register.RefreshAsync(CancellationToken.None);

        _camera.FailWith(new InvalidOperationException(Leaky));
        var answered = await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.CameraModule), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(HealthOf(DevicePart.HeadPosition), Is.EqualTo(PartHealth.Ok(DevicePart.HeadPosition)));
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_speaker.Asked, Is.EqualTo(2));
            Assert.That(answered.Readiness, Is.EqualTo(Readiness.Ready));
        });
    }

    /// <summary>
    /// Each driver's failure stands on its own: two that fail are both unseen, and once one answers again, only the
    /// other is.
    /// </summary>
    [Test]
    public async Task EachDriversFailure_StandsOnItsOwn()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _camera.FailWith(new InvalidOperationException(Leaky));
        _speaker.FailWith(new IOException(Leaky));

        await _register.RefreshAsync(CancellationToken.None);
        var both = Unseen();
        _camera.Answer();
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(both, Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition, Speaker"]));
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Speaker"]));
        });
    }

    /// <summary>
    /// A driver that fails the very first check still shows its parts as unseen, while they wait, not checked yet,
    /// so the camera waits too.
    /// </summary>
    [Test]
    public async Task AFailureOnTheFirstCheck_StillNamesItsParts()
    {
        _camera.FailWith(new InvalidOperationException(Leaky));

        var answered = await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.CameraModule).Reason, Is.EqualTo(PartReason.NotCheckedYet));
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(answered.Readiness, Is.EqualTo(Readiness.Waiting));
        });
    }

    /// <summary>
    /// A failure is logged once, as a warning with the driver's words on one clean line, however many checks it lasts,
    /// and its end once; a check that answers as it did before logs nothing.
    /// </summary>
    [Test]
    public async Task AFailure_IsLoggedOnceAsItStarts_AndOnceAsItEnds()
    {
        await _register.RefreshAsync(CancellationToken.None);
        await _register.RefreshAsync(CancellationToken.None);
        var quiet = _log.Lines;
        var unreachable = new InvalidOperationException(Leaky);

        _camera.FailWith(unreachable);
        for (var check = 0; check < 3; check++)
            await _register.RefreshAsync(CancellationToken.None);
        _camera.Answer();
        for (var check = 0; check < 2; check++)
            await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(quiet, Is.Empty);
            Assert.That(_log.Lines,
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, CheckFailed(unreachable)), (LogLevel.Information, CheckAnswers())
                }));
            Assert.That(_log.Lines[0].Text, Does.Not.Contain("\r").And.Not.Contain("\n"));
        });
    }

    /// <summary>
    /// A check that answers for a part not its own, for one of its own twice, or not once for each of its own, is set
    /// aside whole: even its own parts keep their last health, shown unseen, and one line says what it answered.
    /// </summary>
    [TestCaseSource(nameof(WrongAnswers))]
    public async Task AnAnswerNotExactlyItsOwnParts_IsSetAsideWhole(PartHealth[] wrong)
    {
        var held = new HeldHealthDriver();
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(held, _speaker), _log);
        await AnsweredAsync(register, held, 0, CameraOk);

        await AnsweredAsync(register, held, 1, wrong);

        var answered = new HealthCheckAnsweredWrongHoles(
            "camera_module, head_position", string.Join(", ", wrong.Select(health => health.Part.Wire())));
        Assert.Multiple(() =>
        {
            Assert.That(FittedParts.Select(part => HealthIn(register, part)),
                Is.EqualTo(FittedParts.Select(PartHealth.Ok)));
            Assert.That(UnseenIn(register), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_log.Lines,
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(HealthCheckMessage.HealthCheckAnsweredWrong, answered))
                }));
        });
    }

    /// <summary>
    /// A check that says one of its own parts isn't fitted or isn't monitored, by its condition or by a reason only the
    /// register gives, is set aside whole, since the device's setup says that and not its driver: its parts keep their
    /// last health, shown unseen, and one line names the part and what it said. The next answer that holds is taken,
    /// and the parts are seen again with no restart.
    /// </summary>
    [TestCase(PartCondition.NotFitted, PartReason.NotFitted)]
    [TestCase(PartCondition.NotMonitored, PartReason.NoDriver)]
    [TestCase(PartCondition.Unavailable, PartReason.NotFitted)]
    [TestCase(PartCondition.Degraded, PartReason.NoDriver)]
    [TestCase(PartCondition.Unavailable, PartReason.NotCheckedYet)]
    [TestCase(PartCondition.Degraded, PartReason.NotMonitored)]
    public async Task AnAnswerThatSaysTheSetup_IsSetAsideWhole_UntilOneThatHolds(
        PartCondition said, PartReason reason)
    {
        var held = new HeldHealthDriver();
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(held, _speaker), _log);
        await AnsweredAsync(register, held, 0, CameraOk);

        // The camera module's fault beside the claim would show if any of the answer were kept.
        var claim = new PartHealth(DevicePart.HeadPosition, said, reason);
        await AnsweredAsync(register, held, 1, Down(DevicePart.CameraModule), claim);
        var setAside = FittedParts.Select(part => HealthIn(register, part)).ToList();
        var unseen = UnseenIn(register);

        await AnsweredAsync(register, held, 2, Down(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition));

        var answered = new HealthCheckAnsweredSetupHoles(
            "camera_module, head_position", "head_position", said.Wire(), reason.Wire());
        var warning = MessageText.Format(HealthCheckMessage.HealthCheckAnsweredSetup, answered);
        var cameraDown = HealthLines.PartAnswered(Down(DevicePart.CameraModule));
        Assert.Multiple(() =>
        {
            Assert.That(setAside, Is.EqualTo(FittedParts.Select(PartHealth.Ok)));
            Assert.That(unseen, Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(HealthIn(register, DevicePart.CameraModule), Is.EqualTo(Down(DevicePart.CameraModule)));
            Assert.That(HealthIn(register, DevicePart.HeadPosition),
                Is.EqualTo(PartHealth.Ok(DevicePart.HeadPosition)));
            Assert.That(UnseenIn(register), Is.Empty);
            Assert.That(_log.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, warning), (LogLevel.Information, CheckAnswers()), cameraDown }));
        });
    }

    /// <summary>
    /// Of two checks of one driver at once, an older one that answers after a newer one failed changes nothing: the
    /// newer failure stands, and its parts keep the health they had.
    /// </summary>
    [Test]
    public async Task AnOlderAnswer_AfterANewerFailure_ChangesNothing()
    {
        var held = new HeldHealthDriver();
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(held, _speaker), _log);
        var older = register.RefreshAsync(CancellationToken.None);
        var newer = register.RefreshAsync(CancellationToken.None);

        held.Fail(1, new InvalidOperationException(Leaky));
        await newer;
        held.Answer(0, CameraOk);
        await older;

        Assert.Multiple(() =>
        {
            Assert.That(HealthIn(register, DevicePart.CameraModule).Reason, Is.EqualTo(PartReason.NotCheckedYet));
            Assert.That(UnseenIn(register), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
        });
    }

    /// <summary>
    /// Of two checks of one driver at once, an older one that fails after a newer one answered changes nothing: the
    /// newer answer stands, and its parts are seen.
    /// </summary>
    [Test]
    public async Task AnOlderFailure_AfterANewerAnswer_ChangesNothing()
    {
        var held = new HeldHealthDriver();
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(held, _speaker), _log);
        var older = register.RefreshAsync(CancellationToken.None);
        var newer = register.RefreshAsync(CancellationToken.None);

        held.Answer(1, CameraOk);
        await newer;
        held.Fail(0, new InvalidOperationException(Leaky));
        await older;

        Assert.Multiple(() =>
        {
            Assert.That(HealthIn(register, DevicePart.CameraModule),
                Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(UnseenIn(register), Is.Empty);
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// The caller's own cancellation goes back to the caller, and marks nothing unseen and logs nothing.
    /// </summary>
    [Test]
    public void TheCallersCancellation_GoesBackToIt_AndMarksNothing()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await _register.RefreshAsync(cancelled.Token),
                Throws.InstanceOf<OperationCanceledException>());
            Assert.That(Unseen(), Is.Empty);
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A driver's own cancellation, a timeout of its own while its caller still waits, is its failure, like any other.
    /// </summary>
    [Test]
    public async Task ADriversOwnCancellation_IsItsFailure()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _camera.FailWith(new OperationCanceledException(new CancellationToken(true)));

        await _register.RefreshAsync(CancellationToken.None);

        Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
    }

    /// <summary>
    /// The drivers the device is given are refused, with why, when a part has two, a driver has none, a part is one
    /// the profile doesn't watch, or a part has no driver at all; the drivers as a camera is given them are taken.
    /// </summary>
    [Test]
    public void DriversThatDontMatchTheParts_AreRefused_WithWhy()
    {
        var why = MessageText.Template(DeviceServiceStartMessage.SourcesDontMatch);
        var twice = new FailingHealthDriver(DevicePart.Speaker);
        var none = new FailingHealthDriver();
        var sonar = new FailingHealthDriver(DevicePart.Sonar);

        Assert.Multiple(() =>
        {
            Assert.That(
                () => Built(SourcesOf(_camera, _speaker, new HealthRegister.Source(twice, [DevicePart.Speaker]))),
                Throws.ArgumentException.With.Message.StartsWith(why));
            Assert.That(() => Built(SourcesOf(_camera, _speaker, new HealthRegister.Source(none, []))),
                Throws.ArgumentException.With.Message.StartsWith(why));
            Assert.That(() => Built(SourcesOf(_camera, _speaker, new HealthRegister.Source(sonar, [DevicePart.Sonar]))),
                Throws.ArgumentException.With.Message.StartsWith(why));
            Assert.That(() => Built(SourcesOf(_camera, null!)), Throws.ArgumentException.With.Message.StartsWith(why));
            Assert.That(() => Built(SourcesOf(_camera, _speaker)), Throws.Nothing);
        });
    }

    /// <summary>
    /// Every part but the thermal sensor, the camera's two and the speaker answered by the test's drivers, the frame
    /// store and the presence sensor's two by drivers that always answer, then any more given.
    /// </summary>
    private static HealthRegister.Source[] SourcesOf(
        IReportsHealth camera, IReportsHealth speaker, params HealthRegister.Source[] more) =>
    [
        new(camera, CameraParts),
        new(new FailingHealthDriver(DevicePart.FrameStore), [DevicePart.FrameStore]),
        new(new FailingHealthDriver(DevicePart.Radar, DevicePart.HeatSensor),
            [DevicePart.Radar, DevicePart.HeatSensor]),
        new(speaker, [DevicePart.Speaker]),
        .. more
    ];

    /// <summary>A register for the camera's profile over these drivers, logging nowhere.</summary>
    private static HealthRegister Built(HealthRegister.Source[] sources) =>
        new(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);

    /// <summary>The log's line for the camera's check failing with this, its words cleaned.</summary>
    private static string CheckFailed(Exception failure)
    {
        var failed = new HealthCheckFailedHoles("camera_module, head_position", DiagnosticText.From(failure));
        return MessageText.Format(HealthCheckMessage.HealthCheckFailed, failed);
    }

    /// <summary>The log's line for the camera's check answering again.</summary>
    private static string CheckAnswers()
    {
        var answers = new HealthCheckAnswersHoles("camera_module, head_position");
        return MessageText.Format(HealthCheckMessage.HealthCheckAnswers, answers);
    }

    /// <summary>Each way of watching that fails now, as its kind and its parts in words.</summary>
    private string[] Unseen() => UnseenIn(_register);

    /// <summary>Each way of watching this register holds as failing now, as its kind and its parts in words.</summary>
    private static string[] UnseenIn(HealthRegister register) =>
    [
        .. register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];

    /// <summary>How this part stands in the register now.</summary>
    private PartHealth HealthOf(DevicePart part) => HealthIn(_register, part);

    /// <summary>How this part stands in this register now.</summary>
    private static PartHealth HealthIn(HealthRegister register, DevicePart part) =>
        register.Parts.Single(health => health.Part == part);

    /// <summary>
    /// Refreshes the register, answering the held camera's check with these, and waits for the refresh.
    /// </summary>
    private static async Task AnsweredAsync(
        HealthRegister register, HeldHealthDriver held, int check, params PartHealth[] answers)
    {
        var refresh = register.RefreshAsync(CancellationToken.None);
        held.Answer(check, answers);
        await refresh;
    }

    /// <summary>
    /// Answers that aren't exactly one health for each of the camera's two parts, each saying its own parts are down,
    /// so an answer kept in part would show: one with a part of another driver's, one part twice beside the other, one
    /// part twice in place of the other, one part alone, and nothing.
    /// </summary>
    private static IEnumerable<TestCaseData> WrongAnswers()
    {
        yield return new TestCaseData((object)new[]
            {
                Down(DevicePart.CameraModule), Down(DevicePart.HeadPosition), Down(DevicePart.Speaker)
            })
            .SetName("{m}(another driver's part)");
        yield return new TestCaseData((object)new[]
            {
                Down(DevicePart.CameraModule), Down(DevicePart.CameraModule), Down(DevicePart.HeadPosition)
            })
            .SetName("{m}(a part twice, beside the other)");
        yield return new TestCaseData((object)new[] { Down(DevicePart.CameraModule), Down(DevicePart.CameraModule) })
            .SetName("{m}(a part twice, in place of the other)");
        yield return new TestCaseData((object)new[] { Down(DevicePart.CameraModule) }).SetName("{m}(one part alone)");
        yield return new TestCaseData((object)Array.Empty<PartHealth>()).SetName("{m}(nothing)");
    }

    /// <summary>A part its driver says has stopped answering.</summary>
    private static PartHealth Down(DevicePart part) =>
        new(part, PartCondition.Unavailable, PartReason.NoResponse);
}
