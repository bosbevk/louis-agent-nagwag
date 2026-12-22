using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// What every camera keeps, whatever its head: a whole JPEG in time, stamped within the call, nothing taken for a
/// caller that gave up and still taking after, the scene judged as it is, and health for its own parts in order,
/// saying nothing only the device may say. It runs on the pretend camera and on the real driver over the pretend
/// hardware.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(CameraDriverRig))]
public sealed class CameraContract<TRig> where TRig : ICameraRig, new()
{
    /// <summary>
    /// How long a capture or a scene read may take: the start's qualification deadline, which takes one.
    /// </summary>
    private static readonly TimeSpan CaptureWait = TimeSpan.FromSeconds(10);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>The two bytes a JPEG starts with, its start-of-image marker.</summary>
    private static readonly byte[] StartOfImage = [0xFF, 0xD8];

    /// <summary>The two bytes a whole JPEG ends with, its end-of-image marker.</summary>
    private static readonly byte[] EndOfImage = [0xFF, 0xD9];

    /// <summary>A capture answers within its wait with a whole JPEG, from its first marker to its last.</summary>
    [Test]
    public async Task ACapture_AnswersInTime_WithAWholeJpeg()
    {
        await using var rig = new TRig();

        var frame = await rig.Camera.CaptureAsync(CancellationToken.None).WaitAsync(CaptureWait);

        Assert.Multiple(() =>
        {
            Assert.That(frame.Jpeg.Span[..2].ToArray(), Is.EqualTo(StartOfImage));
            Assert.That(frame.Jpeg.Span[^2..].ToArray(), Is.EqualTo(EndOfImage));
        });
    }

    /// <summary>A picture is stamped, in UTC, at a moment of the camera's clock between asking and answering.</summary>
    [Test]
    public async Task APicture_IsTakenWithinTheCall_InUtc()
    {
        await using var rig = new TRig();

        var before = rig.Clock.GetUtcNow();
        var frame = await rig.Camera.CaptureAsync(CancellationToken.None).WaitAsync(CaptureWait);
        var after = rig.Clock.GetUtcNow();

        Assert.Multiple(() =>
        {
            Assert.That(frame.TakenAtUtc, Is.InRange(before, after));
            Assert.That(frame.TakenAtUtc.Offset, Is.EqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>A capture whose caller has already given up takes no picture, and says so as a cancellation.</summary>
    [Test]
    public async Task ACaptureAlreadyCancelled_Throws()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);

        var capture = async () => await rig.Camera.CaptureAsync(givenUp).WaitAsync(CaptureWait);

        await Assert.ThatAsync(capture, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A capture cancelled by its caller leaves the camera taking pictures: the next one answers.</summary>
    [Test]
    public async Task AfterACancelledCapture_TheNextCaptureAnswers()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await rig.Camera.CaptureAsync(givenUp).WaitAsync(CaptureWait);
        await Assert.ThatAsync(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () => await rig.Camera.CaptureAsync(CancellationToken.None).WaitAsync(CaptureWait);

        await Assert.ThatAsync(next, Throws.Nothing);
    }

    /// <summary>A scene read answers the light of the scene the rig stands in.</summary>
    [Test]
    public async Task ASceneRead_AnswersTheRigsScene()
    {
        await using var rig = new TRig();

        var light = await rig.Camera.ReadSceneLightAsync(CancellationToken.None).WaitAsync(CaptureWait);

        Assert.That(light, Is.EqualTo(rig.JudgedScene));
    }

    /// <summary>A scene read whose caller has already given up judges nothing, and ends as a cancellation.</summary>
    [Test]
    public async Task ASceneReadAlreadyCancelled_Throws()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);

        var read = async () => await rig.Camera.ReadSceneLightAsync(givenUp).WaitAsync(CaptureWait);

        await Assert.ThatAsync(read, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A health check answers each part the contract names for a camera once, in that order.</summary>
    [Test]
    public async Task Health_AnswersEachPartOnce_InTheContractsOrder()
    {
        await using var rig = new TRig();

        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.That(health.Select(part => part.Part), Is.EqualTo(ICamera.Parts));
    }

    /// <summary>
    /// A camera speaks only of its own hardware: no part is said not fitted or not monitored, and every reason is one a
    /// driver may give.
    /// </summary>
    [Test]
    public async Task Health_SaysNothingOnlyTheRegisterMaySay()
    {
        await using var rig = new TRig();

        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.Multiple(() =>
        {
            Assert.That(health.Select(part => part.Condition),
                Has.None.EqualTo(PartCondition.NotFitted).And.None.EqualTo(PartCondition.NotMonitored));
            Assert.That(health.Select(part => part.Reason).OfType<PartReason>(),
                Has.All.Matches<PartReason>(PartReasonOwnership.IsDrivers));
        });
    }

    /// <summary>A camera just set up answers its module ok.</summary>
    [Test]
    public async Task ANewCamera_ItsModuleIsOk()
    {
        await using var rig = new TRig();

        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.That(health.Where(part => part.Part == DevicePart.CameraModule).Select(part => part.Condition),
            Is.EqualTo(new[] { PartCondition.Ok }));
    }

    /// <summary>A health check whose caller has already given up checks nothing, and ends as a cancellation.</summary>
    [Test]
    public async Task AHealthCheckAlreadyCancelled_Throws()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);

        var check = async () => await rig.Camera.CheckHealthAsync(givenUp).WaitAsync(CheckWait);

        await Assert.ThatAsync(check, Throws.InstanceOf<OperationCanceledException>());
    }
}
