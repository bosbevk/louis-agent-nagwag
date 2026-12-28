using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// The picture the driver hands over from an open camera: its time is right whatever the Eye's clock does during the
/// call, it says nothing of its lens, and only the usual one can be had.
/// </summary>
public sealed class FedPictureTests
{
    /// <summary>How the Eye's clock may be set right during a call, in seconds.</summary>
    private static readonly double[] Jumps = [3600, -3600, -0.4];

    /// <summary>A picture asked for with something of its own.</summary>
    private static IEnumerable<TestCaseData> PicturesOfTheirOwn() =>
    [
        new TestCaseData(
                new PictureRequest { Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) })
            .SetArgDisplayNames(nameof(PictureFocus.Automatic)),
        new TestCaseData(new PictureRequest { Focus = new PictureFocus.AtDistance(2.5) })
            .SetArgDisplayNames(nameof(PictureFocus.AtDistance)),
        new TestCaseData(new PictureRequest { Framing = new PictureFraming { Width = 1536 } })
            .SetArgDisplayNames(nameof(PictureRequest.Framing)),
        new TestCaseData(new PictureRequest { Light = new PictureLight { Ev = -0.7 } })
            .SetArgDisplayNames(nameof(PictureRequest.Light)),
        new TestCaseData(new PictureRequest { Finish = new PictureFinish { Sharpness = 1.5 } })
            .SetArgDisplayNames(nameof(PictureRequest.Finish))
    ];

    /// <summary>
    /// The Eye's clock jumps during a call. The first picture taken after the call is still given, by the same
    /// program, with the clock's time now less the picture's age, and nothing is noted of it.
    /// </summary>
    [TestCaseSource(nameof(Jumps))]
    public async Task AClockThatJumpsDuringTheCall_ChangesNeitherThePicture_NorWhetherItsTimeIsRight(double seconds)
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.GoQuiet();
        int notesBefore = bench.Journal.Notes.Count;
        var age = TimeSpan.FromMilliseconds(200);

        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        bench.Clock.Advance(TimeSpan.FromMilliseconds(300));
        long taken = bench.Clock.GetTimestamp();
        bench.Clock.Advance(age);
        bench.Clock.Jump(TimeSpan.FromSeconds(seconds));
        feed.SendTakenAt(taken);
        var frame = await FrameOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(frame.TakenAtUtc, Is.EqualTo(bench.Clock.GetUtcNow() - age));
            Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
            Assert.That(bench.Port.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A picture with a focus, a framing, a light or a finish of its own is refused at once, since the open camera
    /// can't give it. That is no failure: the module stays well with nothing noted or closed, and the next usual one
    /// comes.
    /// </summary>
    [TestCaseSource(nameof(PicturesOfTheirOwn))]
    public async Task APictureWithSettingsOfItsOwn_IsRefused_AndTheModuleStaysWell(PictureRequest request)
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        var notesBefore = bench.Journal.Notes;

        var refused = await CameraBench.OutcomeOfAsync(bench.Driver.CaptureAsync(request, CancellationToken.None));
        var module = await bench.ModuleAsync();
        var next = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        await FrameOfAsync(next);

        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("request"));
            Assert.That(module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(bench.Journal.Notes, Is.EqualTo(notesBefore));
            Assert.That((bench.Port.Openings, bench.Port.Programs), Is.EqualTo((1, 1)));
        });
    }

    /// <summary>
    /// While only a check has the camera, that same picture isn't the caller's mistake but too early. It hears that the
    /// camera is busy, and once the check is over it is a single still with its own settings.
    /// </summary>
    [TestCaseSource(nameof(PicturesOfTheirOwn))]
    public async Task APictureWithSettingsOfItsOwn_DuringACheck_HearsBusy(PictureRequest request)
    {
        var bench = new FeedBench();
        var proving = bench.Hardware.ProveAsync(CancellationToken.None);
        await bench.FeedAsync(1);

        var during = await CameraBench.OutcomeOfAsync(
            bench.Hardware.CaptureStillAsync(request, CancellationToken.None));
        await bench.FinishOpeningAsync(proving, opening: 1);
        await FeedBench.StillOfAsync(bench.Hardware.CaptureStillAsync(request, CancellationToken.None));

        Assert.That(during, Is.TypeOf<CameraBusyException>());
        Assert.That(bench.Stills.Requests, Is.EqualTo(new[] { request }));
    }

    /// <summary>
    /// One that asks for the held lens in so many words is the usual picture, so it is given, and it says nothing of
    /// its lens, since the open camera didn't either.
    /// </summary>
    [Test]
    public async Task APictureThatAsksForTheHeldLens_IsTheUsualOne_AndSaysNothingOfItsLens()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        var held = new PictureRequest { Focus = new PictureFocus.Held() };

        var asked = bench.Driver.CaptureAsync(held, CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        var frame = await FrameOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(frame.Jpeg.Span[..2].ToArray(), Is.EqualTo(new byte[] { 0xFF, 0xD8 }));
            Assert.That(frame.Reading, Is.EqualTo(PictureReading.NotSaid));
        });
    }

    /// <summary>An open camera's time is never missing, so no picture of it is noted as having none.</summary>
    [Test]
    public async Task AnOpenCamerasPicture_AlwaysHasItsTime()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();

        var asked = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        bench.Clock.Advance(FeedBench.Pace);
        var frame = await FrameOfAsync(asked);

        Assert.Multiple(() =>
        {
            Assert.That(frame.TakenAtUtc, Is.EqualTo(bench.Clock.GetUtcNow()));
            Assert.That(bench.Journal.Findings, Is.Empty);
        });
    }

    /// <summary>
    /// A picture that comes as its caller is leaving goes to nobody, a proof's too: the call ends as called off, and
    /// the camera stays open.
    /// </summary>
    [Test]
    public async Task APictureThatComesAsItsCallerLeaves_GoesToNobody([Values] bool isAProof)
    {
        var (bench, _) = await FeedBench.OpenAsync();
        using var callOff = new CancellationTokenSource();
        var asked = isAProof ? bench.Hardware.ProveAsync(callOff.Token) : bench.AskAsync(callOff.Token);

        // The last to register hears of a call-off first, so the picture is there before the call's own wait hears it.
        using var comesFirst = callOff.Token.Register(() =>
        {
            bench.Clock.Advance(FeedBench.Pace);
            SpinWait.SpinUntil(() => asked.IsCompleted, TimeSpan.FromSeconds(5));
        });
        await callOff.CancelAsync();

        Assert.That(await CameraBench.OutcomeOfAsync(asked), Is.InstanceOf<OperationCanceledException>());
        Assert.That(bench.Port.Programs, Is.EqualTo(1));
    }

    /// <summary>The picture a call gave, failing when it doesn't come in real time or the call failed.</summary>
    private static async Task<CameraFrame> FrameOfAsync(Task<CameraFrame> call)
    {
        Assert.That(await CameraBench.OutcomeOfAsync(call), Is.Null, "no picture came");
        return await call;
    }
}
