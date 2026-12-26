using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every camera keeps, whatever its head: a whole JPEG in time, stamped within the call, nothing taken for a
/// caller that gave up and still taking after, the scene judged as it is, and health for its own parts in order,
/// saying nothing only the device may say. Each check runs on a rig of its own, which whoever runs it makes and lets
/// go.
/// </summary>
public static class CameraContract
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

    // A check with more waits than the longest one here, two captures, also needs a longer WholeCheckDeadline on the
    // bench's camera rig.
    /// <summary>Every check a camera must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ICameraRig, Task>>(ACapture_AnswersInTime_WithAWholeJpeg)
            .SetName(nameof(ACapture_AnswersInTime_WithAWholeJpeg)),
        new TestCaseData<Func<ICameraRig, Task>>(APicture_IsTakenWithinTheCall_InUtc)
            .SetName(nameof(APicture_IsTakenWithinTheCall_InUtc)),
        new TestCaseData<Func<ICameraRig, Task>>(ACaptureAlreadyCancelled_Throws)
            .SetName(nameof(ACaptureAlreadyCancelled_Throws)),
        new TestCaseData<Func<ICameraRig, Task>>(AfterACancelledCapture_TheNextCaptureAnswers)
            .SetName(nameof(AfterACancelledCapture_TheNextCaptureAnswers)),
        new TestCaseData<Func<ICameraRig, Task>>(ASceneRead_AnswersTheRigsScene)
            .SetName(nameof(ASceneRead_AnswersTheRigsScene)),
        new TestCaseData<Func<ICameraRig, Task>>(ASceneReadAlreadyCancelled_Throws)
            .SetName(nameof(ASceneReadAlreadyCancelled_Throws)),
        new TestCaseData<Func<ICameraRig, Task>>(Health_AnswersEachPartOnce_InTheContractsOrder)
            .SetName(nameof(Health_AnswersEachPartOnce_InTheContractsOrder)),
        new TestCaseData<Func<ICameraRig, Task>>(Health_SaysNothingOnlyTheRegisterMaySay)
            .SetName(nameof(Health_SaysNothingOnlyTheRegisterMaySay)),
        new TestCaseData<Func<ICameraRig, Task>>(ANewCamera_ItsModuleIsOk)
            .SetName(nameof(ANewCamera_ItsModuleIsOk)),
        new TestCaseData<Func<ICameraRig, Task>>(AHealthCheckAlreadyCancelled_Throws)
            .SetName(nameof(AHealthCheckAlreadyCancelled_Throws))
    ];

    /// <summary>A capture answers within its wait with a whole JPEG, from its first marker to its last.</summary>
    public static async Task ACapture_AnswersInTime_WithAWholeJpeg(ICameraRig rig)
    {
        var frame = await rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(CaptureWait);

        Assert.Multiple(() =>
        {
            Assert.That(frame.Jpeg.Span[..2].ToArray(), Is.EqualTo(StartOfImage));
            Assert.That(frame.Jpeg.Span[^2..].ToArray(), Is.EqualTo(EndOfImage));
        });
    }

    /// <summary>A picture is stamped, in UTC, at a moment of the camera's clock between asking and answering.</summary>
    public static async Task APicture_IsTakenWithinTheCall_InUtc(ICameraRig rig)
    {
        var before = rig.Clock.GetUtcNow();
        var frame = await rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(CaptureWait);
        var after = rig.Clock.GetUtcNow();

        Assert.Multiple(() =>
        {
            Assert.That(frame.TakenAtUtc, Is.InRange(before, after));
            Assert.That(frame.TakenAtUtc.Offset, Is.EqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>A capture whose caller has already given up takes no picture, and says so as a cancellation.</summary>
    public static async Task ACaptureAlreadyCancelled_Throws(ICameraRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        var capture = async () => await rig.Camera.CaptureAsync(PictureRequest.Usual, givenUp).WaitAsync(CaptureWait);

        await Assert.ThatAsync(capture, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A capture cancelled by its caller leaves the camera taking pictures: the next one answers.</summary>
    public static async Task AfterACancelledCapture_TheNextCaptureAnswers(ICameraRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await rig.Camera.CaptureAsync(PictureRequest.Usual, givenUp).WaitAsync(CaptureWait);
        await Assert.ThatAsync(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () =>
            await rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(CaptureWait);

        await Assert.ThatAsync(next, Throws.Nothing);
    }

    /// <summary>A scene read answers the light of the scene the rig stands in.</summary>
    public static async Task ASceneRead_AnswersTheRigsScene(ICameraRig rig)
    {
        var light = await rig.Camera.ReadSceneLightAsync(CancellationToken.None).WaitAsync(CaptureWait);

        Assert.That(light, Is.EqualTo(rig.JudgedScene));
    }

    /// <summary>A scene read whose caller has already given up judges nothing, and ends as a cancellation.</summary>
    public static async Task ASceneReadAlreadyCancelled_Throws(ICameraRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        var read = async () => await rig.Camera.ReadSceneLightAsync(givenUp).WaitAsync(CaptureWait);

        await Assert.ThatAsync(read, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A health check answers each part the contract names for a camera once, in that order.</summary>
    public static async Task Health_AnswersEachPartOnce_InTheContractsOrder(ICameraRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.That(health.Select(part => part.Part), Is.EqualTo(ICamera.Parts));
    }

    /// <summary>
    /// A camera speaks only of its own hardware: no part is said not fitted or not monitored, and every reason is one a
    /// driver may give.
    /// </summary>
    public static async Task Health_SaysNothingOnlyTheRegisterMaySay(ICameraRig rig)
    {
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
    public static async Task ANewCamera_ItsModuleIsOk(ICameraRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.That(health.Where(part => part.Part == DevicePart.CameraModule).Select(part => part.Condition),
            Is.EqualTo(new[] { PartCondition.Ok }));
    }

    /// <summary>A health check whose caller has already given up checks nothing, and ends as a cancellation.</summary>
    public static async Task AHealthCheckAlreadyCancelled_Throws(ICameraRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        var check = async () => await rig.Camera.CheckHealthAsync(givenUp).WaitAsync(CheckWait);

        await Assert.ThatAsync(check, Throws.InstanceOf<OperationCanceledException>());
    }
}
