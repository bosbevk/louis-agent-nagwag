using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Health;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// A driver's call through PartCalls: a hardware fault for a part of the call marks it down at once and still reaches
/// the caller; a cancellation, a refused argument, or a fault named for another part marks nothing down.
/// </summary>
public class PartCallsTests
{
    /// <summary>The parts a camera's capture concerns.</summary>
    private static readonly DevicePart[] Capture = [DevicePart.CameraModule];

    private PretendCamera _camera = null!;
    private HealthRegister _register = null!;
    private RecordingLogger<PartCalls> _log = null!;
    private PartCalls _calls = null!;

    /// <summary>A register for a complete camera, every part unchecked, and its calls.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera();
        HashSet<DevicePart> complete =
        [
            DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
            DevicePart.HeatSensor, DevicePart.ThermalSensor, DevicePart.Speaker
        ];
        _register = new HealthRegister(DeviceProfile.Camera, complete, [_camera]);
        _log = new RecordingLogger<PartCalls>();
        _calls = new PartCalls(_register, _log);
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
            Assert.That(ReasonOf(DevicePart.CameraModule),
                Is.EqualTo(MessageText.Template(HealthMessage.NotCheckedYet)));
        });
    }

    /// <summary>
    /// A hardware fault for the call's part marks that part down at once, and the caller still sees it.
    /// </summary>
    [Test]
    public void AFaultForThePartOfTheCall_MarksItDown_AndReachesTheCaller()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, "no frame for two seconds");

        var thrown = Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(fault));
            Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo("no frame for two seconds"));
            Assert.That(_register.Readiness, Is.EqualTo(Readiness.Lost));
        });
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

        Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo(MessageText.Template(HealthMessage.NotCheckedYet)));
        Assert.That(_register.Readiness, Is.EqualTo(Readiness.Waiting));
    }

    /// <summary>
    /// A fault named for a part the call doesn't hold marks nothing down, and is logged as a driver's error.
    /// </summary>
    [Test]
    public void AFaultForAnotherPart_MarksNothingDown_AndIsLogged()
    {
        var fault = new PartFailedException(DevicePart.HeadPosition, "lost its index");
        var mismatch = new FailedPartNotInCallHoles("head_position", "camera_module");

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException(fault), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(ConditionOf(DevicePart.HeadPosition), Is.EqualTo(PartCondition.Unavailable));
            Assert.That(ReasonOf(DevicePart.HeadPosition),
                Is.EqualTo(MessageText.Template(HealthMessage.NotCheckedYet)));
            Assert.That(_log.Lines,
                Is.EqualTo(
                    new[] { (LogLevel.Warning, MessageText.Format(HealthMessage.FailedPartNotInCall, mismatch)) }));
        });
    }

    /// <summary>A fault from a call that answers a value marks its part down too.</summary>
    [Test]
    public void AFaultFromACallWithAnAnswer_MarksItsPartDown()
    {
        var fault = new PartFailedException(DevicePart.CameraModule, "sensor timed out");

        Assert.ThrowsAsync<PartFailedException>(() =>
            _calls.RunAsync(Capture, _ => Task.FromException<int>(fault), CancellationToken.None));

        Assert.That(ReasonOf(DevicePart.CameraModule), Is.EqualTo("sensor timed out"));
    }

    /// <summary>How the register holds a part now.</summary>
    private PartCondition ConditionOf(DevicePart part) =>
        _register.Parts.Single(health => health.Part == part).Condition;

    /// <summary>Why the register holds a part as it does.</summary>
    private string ReasonOf(DevicePart part) => _register.Parts.Single(health => health.Part == part).Reason;
}
