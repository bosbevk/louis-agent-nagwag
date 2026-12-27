using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;
using Nagwag.Devices.Service.Messages.HealthCheck;
using Nagwag.Devices.Service.Messages.HealthCheck.Holes;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A driver's health check that throws a part's fault speaks only for that part, and only when the part is its own:
/// the part is marked down and seen, the driver's other parts keep their last health, unseen, and a fault named for
/// another driver's part changes no part and sees none of its own.
/// </summary>
public class HealthCheckFaultTests
{
    /// <summary>The camera's two parts, which its driver answers for.</summary>
    private static readonly DevicePart[] CameraParts = [DevicePart.CameraModule, DevicePart.HeadPosition];

    /// <summary>The head's own fault, as its driver reports it.</summary>
    private static PartFailedException HeadLost => new(DevicePart.HeadPosition, PartReason.PositionLost);

    private FailingHealthDriver _camera = null!;
    private FailingHealthDriver _speaker = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private HealthRegister _register = null!;

    /// <summary>
    /// A register for a camera whose drivers all answer ok, its camera and speaker drivers the test's, and its log
    /// kept.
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
    /// A check that failed, then throws a fault for another driver's part, clears none of its own parts' unseen
    /// health check, and marks no part down, the other driver's included.
    /// </summary>
    [Test]
    public async Task AFaultForAnotherDriversPart_ClearsNoneOfItsUnseenParts()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _camera.FailWith(new InvalidOperationException("unreachable"));
        await _register.RefreshAsync(CancellationToken.None);
        var before = _register.Parts;

        _camera.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_register.Parts, Is.EqualTo(before));
        });
    }

    /// <summary>
    /// A check that answered, then throws a fault for another driver's part, leaves its own parts unseen with their
    /// last health, and the fault is logged once, as they become unseen, however many checks it lasts.
    /// </summary>
    [Test]
    public async Task AFaultForAnotherDriversPart_LeavesItsPartsUnseen_AndIsLoggedOnce()
    {
        await _register.RefreshAsync(CancellationToken.None);
        var before = _register.Parts;

        _camera.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        for (var check = 0; check < 3; check++)
            await _register.RefreshAsync(CancellationToken.None);

        var named = new HealthCheckNamedAnotherPartHoles("camera_module, head_position", "speaker");
        var line = MessageText.Format(HealthCheckMessage.HealthCheckNamedAnotherPart, named);
        Assert.Multiple(() =>
        {
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule, HeadPosition"]));
            Assert.That(_register.Parts, Is.EqualTo(before));
            Assert.That(_log.Lines, Is.EqualTo(new[] { (LogLevel.Warning, line) }));
        });
    }

    /// <summary>
    /// Of a camera whose two parts were seen ok, a check that throws the head's fault marks the head down and seen,
    /// while the module keeps its ok, unseen, and the mark-down and the module left unseen are each logged.
    /// </summary>
    [Test]
    public async Task AFaultForOneOwnPart_SeesOnlyThatPart_AndLeavesItsSiblingUnseen()
    {
        await _register.RefreshAsync(CancellationToken.None);

        _camera.FailWith(HeadLost);
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.HeadPosition),
                Is.EqualTo(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable,
                    PartReason.PositionLost)));
            Assert.That(HealthOf(DevicePart.CameraModule), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: CameraModule"]));
            Assert.That(_log.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MarkedDown()), (LogLevel.Warning, OnlyFault()) }));
        });
    }

    /// <summary>
    /// A sibling a failed check left unseen stays unseen when the next check throws the head's fault, while the head
    /// is seen again; a whole answer after it sees both again.
    /// </summary>
    [Test]
    public async Task AnUnseenSibling_StaysUnseen_UntilAWholeAnswer()
    {
        await _register.RefreshAsync(CancellationToken.None);
        _camera.FailWith(new InvalidOperationException("unreachable"));
        await _register.RefreshAsync(CancellationToken.None);

        _camera.FailWith(HeadLost);
        await _register.RefreshAsync(CancellationToken.None);
        var afterTheFault = Unseen();
        _camera.Answer();
        await _register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheFault, Is.EqualTo((string[])["HealthCheck: CameraModule"]));
            Assert.That(Unseen(), Is.Empty);
            Assert.That(HealthOf(DevicePart.HeadPosition), Is.EqualTo(PartHealth.Ok(DevicePart.HeadPosition)));
        });
    }

    /// <summary>
    /// A one-part driver's fault from its check is a whole answer: the speaker is marked down and seen, and no line
    /// speaks of parts left unseen.
    /// </summary>
    [Test]
    public async Task AOnePartDriversFault_LeavesNothingUnseen()
    {
        await _register.RefreshAsync(CancellationToken.None);

        _speaker.FailWith(new PartFailedException(DevicePart.Speaker, PartReason.NoResponse));
        await _register.RefreshAsync(CancellationToken.None);

        var down = new PartMarkedDownHoles("speaker", "no_response");
        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.Speaker).Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(Unseen(), Is.Empty);
            Assert.That(_log.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(HealthMessage.PartMarkedDown, down)) }));
        });
    }

    /// <summary>
    /// Of two checks of the camera at once, an older one that throws the head's fault after a newer one answered
    /// changes nothing: both parts stay ok and seen, and nothing is logged.
    /// </summary>
    [Test]
    public async Task AnOlderFault_AfterANewerAnswer_ChangesNothing()
    {
        var held = new HeldHealthDriver();
        var register = new HealthRegister(DeviceProfile.Camera, SourcesOf(held, _speaker), _log);
        var older = register.RefreshAsync(CancellationToken.None);
        var newer = register.RefreshAsync(CancellationToken.None);

        held.Answer(1, [.. CameraParts.Select(PartHealth.Ok)]);
        await newer;
        held.Fail(0, HeadLost);
        await older;

        Assert.Multiple(() =>
        {
            Assert.That(register.Parts.Single(health => health.Part == DevicePart.HeadPosition),
                Is.EqualTo(PartHealth.Ok(DevicePart.HeadPosition)));
            Assert.That(UnseenIn(register), Is.Empty);
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// Every part but the thermal sensor: the camera's two and the speaker answered by these drivers, the frame store
    /// and the presence sensor's two by drivers that always answer.
    /// </summary>
    private static HealthRegister.Source[] SourcesOf(IReportsHealth camera, IReportsHealth speaker) =>
    [
        new(camera, CameraParts),
        new(new FailingHealthDriver(DevicePart.FrameStore), [DevicePart.FrameStore]),
        new(new FailingHealthDriver(DevicePart.Radar, DevicePart.HeatSensor),
            [DevicePart.Radar, DevicePart.HeatSensor]),
        new(speaker, [DevicePart.Speaker])
    ];

    /// <summary>The log's line for the head marked down as its position lost.</summary>
    private static string MarkedDown()
    {
        var down = new PartMarkedDownHoles("head_position", "position_lost");
        return MessageText.Format(HealthMessage.PartMarkedDown, down);
    }

    /// <summary>The log's line for the camera's check answering only with the head's fault.</summary>
    private static string OnlyFault()
    {
        var onlyFault = new HealthCheckAnsweredOnlyFaultHoles("head_position", "camera_module");
        return MessageText.Format(HealthCheckMessage.HealthCheckAnsweredOnlyFault, onlyFault);
    }

    /// <summary>How this part stands in the register now.</summary>
    private PartHealth HealthOf(DevicePart part) => _register.Parts.Single(health => health.Part == part);

    /// <summary>Each way of watching that fails now, as its kind and its parts in words.</summary>
    private string[] Unseen() => UnseenIn(_register);

    /// <summary>Each way of watching this register holds as failing now, as its kind and its parts in words.</summary>
    private static string[] UnseenIn(HealthRegister register) =>
    [
        .. register.Report(OperatingState.Watching, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];
}
