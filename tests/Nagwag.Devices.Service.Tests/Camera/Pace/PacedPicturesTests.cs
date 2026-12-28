using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Service.Camera.CameraPictures;

namespace Nagwag.Devices.Service.Tests.Camera.Pace;

/// <summary>
/// A caller's picture at the callers' pace, on a slowed camera: which pictures the minute counts from, and that the
/// camera is free again however the asking ends.
/// </summary>
public sealed class PacedPicturesTests
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly SteppedClock _clock = new();
    private readonly ShownWarmth _warmth = new(WarmthStage.Slowed);
    private CameraStates _states = null!;
    private CameraWork _work = null!;
    private CallersPace _pace = null!;

    /// <summary>A camera's work and pace of this test's own.</summary>
    [SetUp]
    public void SetUp()
    {
        _warmth.BeforeAnswering = () => { };
        _states = new CameraStates(_clock);
        _work = new CameraWork(_states, _clock);
        _pace = new CallersPace(_warmth, _clock);
    }

    /// <summary>The state's lease goes with it.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>
    /// Two callers ask at once. One gets the picture, the other hears that the camera is busy, and a third who asks
    /// right after shares their minute.
    /// </summary>
    [Test]
    public async Task TwoCallersAtOnce_ShareOnePace()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        var first = TakeAsync(camera);
        await camera.Capturing.WaitAsync(Patience);
        var second = await TakeAsync(camera);
        camera.LetGo();
        var taken = await first;
        var third = await TakeAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(taken, Is.TypeOf<Taking.Taken>());
            Assert.That(CodeOf(second), Is.EqualTo(((ToolRefusal?)ToolRefusal.CameraBusy, (int?)null)));
            Assert.That(CodeOf(third), Is.EqualTo(((ToolRefusal?)ToolRefusal.TooSoon, (int?)60)));
            Assert.That(camera.CapturesAsked, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A picture that was cut off, or that failed, warmed the camera, so the minute counts from its end. A camera that
    /// was busy or held back, or refused what it was asked for, took none, so nobody waits for it.
    /// </summary>
    [TestCaseSource(nameof(Endings))]
    public async Task OnlyAStillThatRan_BeginsTheMinute(Exception ending, bool isCounted)
    {
        var camera = new FailingCamera(captureFailure: ending);
        await ((Task)TakeAsync(camera)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        var wait = await _pace.FindWaitAsync();

        Assert.That(wait?.SecondsLeft, Is.EqualTo(isCounted ? 60 : (int?)null));
        Assert.That(IsFree(), Is.True);
    }

    /// <summary>
    /// The state ends while the camera is asked how warm it is, before a refusal. The caller hears of the state, not of
    /// a wait, and the camera is free.
    /// </summary>
    [Test]
    public async Task TheStateEndsAsTheyAreRefused_TheyHearOfThat_AndTheCameraIsFree()
    {
        _pace.NoteStillEnded();
        _warmth.BeforeAnswering = () => _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        var taking = TakeAsync(new HeldCamera(stopsAt: AimAngles.Home));

        Assert.That(async () => await taking.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(IsFree(), Is.True);
    }

    /// <summary>A camera that never says how warm it is still gives its picture, and is free again.</summary>
    [Test]
    public async Task TheWarmthNeverAnswers_ThePictureComesAllTheSame()
    {
        using var answers = new ManualResetEventSlim();
        _warmth.BeforeAnswering = () => answers.Wait(TimeSpan.FromMinutes(1));
        _pace.NoteStillEnded();
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.LetGo();
        int askedBefore = _warmth.Asked;
        var taking = TakeAsync(camera);
        Assert.That(() => _warmth.Asked, Is.GreaterThan(askedBefore).After(5000, 10));

        _clock.Advance(CallersPace.WarmthDeadline);
        var taken = await taking.WaitAsync(Patience);
        answers.Set();

        Assert.That(taken, Is.TypeOf<Taking.Taken>());
        Assert.That(IsFree(), Is.True);
    }

    /// <summary>Each way a picture can end without one, and whether a still ran.</summary>
    private static IEnumerable<TestCaseData> Endings()
    {
        yield return new TestCaseData(new OperationCanceledException(), true).SetArgDisplayNames("cut off");
        yield return new TestCaseData(new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault), true)
            .SetArgDisplayNames("failed");
        yield return new TestCaseData(new CameraBusyException(), false).SetArgDisplayNames("busy");
        yield return new TestCaseData(CameraHeldBackException.CreateTooSoon(TimeSpan.FromSeconds(4)), false)
            .SetArgDisplayNames("held back");
        yield return new TestCaseData(CameraHeldBackException.CreateKeptClosed(), false)
            .SetArgDisplayNames("kept closed");
        yield return new TestCaseData(new ArgumentOutOfRangeException("request"), false)
            .SetArgDisplayNames("request refused");
        yield return new TestCaseData(new ArgumentOutOfRangeException("celsius"), true)
            .SetArgDisplayNames("broke on something else");
    }

    /// <summary>A caller asks this camera for a picture, under the state now.</summary>
    private Task<Taking> TakeAsync(ICamera camera)
    {
        var pictures = new CameraPictures(camera, _work, LonePartCalls.Create(), _pace, TimeSpan.FromSeconds(10),
            PictureRequest.Usual);
        return pictures.TakeAsync(_states.Ticket, CancellationToken.None);
    }

    /// <summary>The code of a refusal, with the seconds beside it.</summary>
    private static (ToolRefusal? Code, int? SecondsLeft) CodeOf(Taking taking) =>
        taking is Taking.Refused refused ? (refused.Code, refused.SecondsLeft) : (null, null);

    /// <summary>Whether the camera can be taken for another job.</summary>
    private bool IsFree()
    {
        var isTaken = _work.TryTake(CameraJob.ReadScene, _states.Ticket, CancellationToken.None, out var joined, out _);
        joined?.Dispose();
        if (isTaken) _work.Free();
        return isTaken;
    }
}
