using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Health.Reporting;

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

    private PretendCamera _camera = null!;
    private HealthRegister _register = null!;
    private RecordingLogger<HealthRegister> _log = null!;
    private PartCalls _calls = null!;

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
        _calls = new PartCalls(_register);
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
        var saying = new PartMarkedDownSayingHoles("camera_module", "no_response", DiagnosticText.From(Leaky));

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
}
