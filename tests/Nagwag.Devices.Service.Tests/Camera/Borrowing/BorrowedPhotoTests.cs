using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using static Nagwag.Devices.Service.Camera.CameraPictures;

namespace Nagwag.Devices.Service.Tests.Camera.Borrowing;

/// <summary>
/// A photo with settings of its own gives way, over the real camera's driver and the pretend hardware: who hears what,
/// that no second program ever starts beside the first, and that nobody takes it for a fault.
/// </summary>
internal sealed class BorrowedPhotoTests
{
    /// <summary>What whoever borrowed the camera hears, whoever needed it.</summary>
    private const string GaveWay =
        "The camera was needed for other work that comes first, so this picture was called off and none was kept.\n" +
        "Nothing is broken.\n" +
        "Ask once more in a few seconds; if the camera is still needed, stop asking and say so.";

    /// <summary>What whoever asks to borrow the camera hears while somebody comes first.</summary>
    private const string SomebodyWaits =
        "Other work that comes first needs the camera, so this picture wasn't taken. Nothing is broken.\n" +
        "Ask once more in a few seconds; if the camera is still needed, stop asking and say so.";

    /// <summary>A photo that looks for focus, as no ordinary one does here.</summary>
    private static readonly PictureRequest Focused =
        new() { Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) };

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>
    /// An ordinary photo is asked for during a borrowed one. The borrowed one's program is seen to its end, and only
    /// then the next one starts, with today's settings and its whole ten seconds.
    /// </summary>
    [Test]
    public async Task AnOrdinaryPhoto_ComesOnceTheBorrowedOneHasEnded()
    {
        using var rig = await WorkingAsync();
        var pictures = rig.CreatePictures();
        var first = rig.Hardware.HoldPastItsCallOff();
        var before = rig.Hardware.StillsStarted;
        var borrowing = pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await first.Reached.WaitAsync(TrialRig.Patience);

        var taking = pictures.TakeAsync(rig.Ticket, CancellationToken.None);
        rig.Clock.Advance(TimeSpan.FromSeconds(2.9));
        await TrialRig.WaitAMomentAsync();
        var startedWhileItRan = rig.Hardware.StillsStarted - before;
        var second = rig.Hardware.HoldPastItsCallOff();
        first.Release();
        var borrowed = await borrowing.WaitAsync(TrialRig.Patience);
        await second.Reached.WaitAsync(TrialRig.Patience);

        rig.Clock.Advance(TrialRig.Deadline - Tick);
        await TrialRig.WaitAMomentAsync();
        var endedEarly = taking.IsCompleted;
        second.Release();
        var taken = await taking.WaitAsync(TrialRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(startedWhileItRan, Is.EqualTo(1), "a second program was started beside the first");
            Assert.That(borrowed, Is.EqualTo(new Taking.Refused(GaveWay, ToolRefusal.CameraBusy)));
            Assert.That(endedEarly, Is.False, "it had less than its ten seconds");
            Assert.That(taken, Is.TypeOf<Taking.Taken>());
            Assert.That(rig.Hardware.Requests.Skip(before), Is.EqualTo(new[] { Focused, PictureRequest.Usual }));
        });
    }

    /// <summary>
    /// Whoever needed the camera, the borrower hears the same sentence, and the camera's module is still well.
    /// </summary>
    [TestCaseSource(nameof(WhoeverNeedsTheCamera))]
    public async Task WhoeverNeededTheCamera_TheBorrowerHearsOneSentence(Func<TrialRig, Task> needAsync)
    {
        using var rig = await WorkingAsync();
        var held = rig.Hardware.Hold();
        var borrowing = rig.CreatePictures().BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(TrialRig.Patience);

        await needAsync(rig).WaitAsync(TrialRig.Patience);

        Assert.That(await borrowing.WaitAsync(TrialRig.Patience),
            Is.EqualTo(new Taking.Refused(GaveWay, ToolRefusal.CameraBusy)));
        await AssertTheCameraIsWellAsync(rig);
    }

    /// <summary>
    /// The borrower left, or the state ended, while the photo was being called off. That is what the gate hears, and
    /// never that it gave way.
    /// </summary>
    [Test]
    public async Task TheBorrowerLeftAsWell_OrTheStateEnded_ThatIsWhatHeHears([Values] bool heLeft)
    {
        using var rig = await WorkingAsync();
        using var caller = new CancellationTokenSource();
        var ticket = rig.Ticket;
        var pictures = rig.CreatePictures();
        var held = rig.Hardware.HoldPastItsCallOff();
        var borrowing = pictures.BorrowAsync(Focused, ticket, caller.Token);
        await held.Reached.WaitAsync(TrialRig.Patience);
        var taking = pictures.TakeAsync(ticket, CancellationToken.None);

        if (heLeft) await caller.CancelAsync();
        else rig.Enter(OperatingState.Fault);
        held.Release();
        var ended = Assert.CatchAsync(() => borrowing.WaitAsync(TrialRig.Patience));
        await ((Task)taking).WaitAsync(TrialRig.Patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        Assert.That(ended, Is.InstanceOf<OperationCanceledException>());
        Assert.That(ticket.IsEndedBy(ended!), Is.EqualTo(!heLeft));
        await AssertTheCameraIsWellAsync(rig);
    }

    /// <summary>
    /// A health check says well during a borrowed photo and while that is called off, and stops neither it nor the
    /// ordinary one after it.
    /// </summary>
    [Test]
    public async Task AHealthCheckMeanwhile_SaysWell_AndStopsNothing()
    {
        using var rig = await WorkingAsync();
        var pictures = rig.CreatePictures();
        var held = rig.Hardware.HoldPastItsCallOff();
        var borrowing = pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(TrialRig.Patience);

        await AssertTheCameraIsWellAsync(rig);
        Assert.That(borrowing.IsCompleted, Is.False, "during it");
        var taking = pictures.TakeAsync(rig.Ticket, CancellationToken.None);
        await AssertTheCameraIsWellAsync(rig);
        held.Release();

        Assert.That(await taking.WaitAsync(TrialRig.Patience), Is.TypeOf<Taking.Taken>());
        await borrowing.WaitAsync(TrialRig.Patience);
    }

    /// <summary>
    /// On a camera its heat has slowed, a borrowed photo that was called off counts from its end as any other. So the
    /// ordinary one hears how long to wait, by the callers' minute or the camera's own ten seconds, and never that the
    /// camera is busy.
    /// </summary>
    [Test]
    public async Task OnASlowedCamera_TheOrdinaryOneHearsHowLongToWait([Values] bool afterAMovement)
    {
        using var rig = await WorkingAsync();
        var pictures = await SlowAsync(rig, afterAMovement);
        var held = rig.Hardware.Hold();
        var borrowing = pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(TrialRig.Patience);

        var answer = await pictures.TakeAsync(rig.Ticket, CancellationToken.None).WaitAsync(TrialRig.Patience);

        var refused = answer as Taking.Refused;
        Assert.That((refused?.Code, refused?.SecondsLeft),
            Is.EqualTo(((ToolRefusal?)ToolRefusal.TooSoon, (int?)(afterAMovement ? 10 : 60))));
        Assert.That(((Taking.Refused)await borrowing).Why, Is.EqualTo(GaveWay));
    }

    /// <summary>
    /// An ordinary photo told to wait behind a borrowed one comes when it is back, a second late even: whoever asks to
    /// borrow the camera until then hears that somebody waits. When it never comes back, the camera is lent again.
    /// </summary>
    [Test]
    public async Task ToldToWait_TheOrdinaryOneComesBeforeANewBorrowedOne(
        [Values] bool afterAMovement, [Values] bool itComes)
    {
        using var rig = await WorkingAsync();
        var pictures = await SlowAsync(rig, afterAMovement);
        var held = rig.Hardware.Hold();
        var borrowing = pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(TrialRig.Patience);
        var refused = (Taking.Refused)await pictures.TakeAsync(rig.Ticket, CancellationToken.None)
            .WaitAsync(TrialRig.Patience);
        await borrowing.WaitAsync(TrialRig.Patience);

        var during = await BorrowAsync();
        rig.Clock.Advance(TimeSpan.FromSeconds(refused.SecondsLeft!.Value + 1));
        var justBefore = await BorrowAsync();
        var afterwards = itComes
            ? await pictures.TakeAsync(rig.Ticket, CancellationToken.None).WaitAsync(TrialRig.Patience)
            : null;
        if (!itComes)
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(4));
            afterwards = await BorrowAsync();
        }

        var somebodyWaits = new Taking.Refused(SomebodyWaits, ToolRefusal.CameraBusy);
        Assert.Multiple(() =>
        {
            Assert.That(during, Is.EqualTo(somebodyWaits), "while the camera rests");
            Assert.That(justBefore, Is.EqualTo(somebodyWaits), "once it has rested");
            Assert.That(afterwards, Is.TypeOf<Taking.Taken>(), itComes ? "the ordinary one" : "the borrowed one");
        });

        Task<Taking> BorrowAsync() =>
            pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None).WaitAsync(TrialRig.Patience);
    }

    /// <summary>A borrower told to wait keeps the camera from nobody, the next borrower neither.</summary>
    [Test]
    public async Task ABorrowerToldToWait_KeepsTheCameraFromNobody()
    {
        using var rig = await WorkingAsync();
        var pictures = await SlowAsync(rig, afterAMovement: true);
        await pictures.TakeAsync(rig.Ticket, CancellationToken.None).WaitAsync(TrialRig.Patience);

        for (var ask = 0; ask < 2; ask++)
        {
            var refused = (Taking.Refused)await pictures.BorrowAsync(Focused, rig.Ticket, CancellationToken.None)
                .WaitAsync(TrialRig.Patience);
            Assert.That((refused.Code, refused.SecondsLeft), Is.EqualTo(((ToolRefusal?)ToolRefusal.TooSoon, (int?)10)));
        }
    }

    /// <summary>
    /// Slows this camera by its heat, rested so that a photo may come now, and gives what takes its photos, at the
    /// callers' minute or as after a movement.
    /// </summary>
    private static async Task<CameraPictures> SlowAsync(TrialRig rig, bool afterAMovement)
    {
        var pace = new CallersPace(new ShownWarmth(WarmthStage.Slowed), rig.Clock);
        if (afterAMovement) pace.Quicken();
        rig.Hardware.SetSensorCelsius(49);
        await rig.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        return rig.CreatePictures(pace);
    }

    /// <summary>An ordinary photo, the Eye's look at the light, its turn and a trial.</summary>
    private static IEnumerable<TestCaseData> WhoeverNeedsTheCamera()
    {
        Func<TrialRig, Task> photo = rig => rig.CreatePictures().TakeAsync(rig.Ticket, CancellationToken.None);
        Func<TrialRig, Task> light = rig => rig.LookAtTheLightAsync();
        Func<TrialRig, Task> turn = rig => TakeAndFreeAsync(rig, CameraJob.AimAt(new AimAngles(10, 0)));
        Func<TrialRig, Task> trial = rig => TakeAndFreeAsync(rig, CameraJob.Capture);
        yield return new TestCaseData(photo).SetArgDisplayNames("an ordinary photo");
        yield return new TestCaseData(light).SetArgDisplayNames("the light");
        yield return new TestCaseData(turn).SetArgDisplayNames("a turn");
        yield return new TestCaseData(trial).SetArgDisplayNames("a trial");
    }

    /// <summary>Takes the camera as the Eye's own jobs and a trial do, and frees it at once.</summary>
    private static async Task TakeAndFreeAsync(TrialRig rig, CameraJob job)
    {
        (await rig.Work.TakeWhenFreeAsync(job, rig.Ticket, CancellationToken.None)).Dispose();
        rig.Work.Free();
    }

    /// <summary>A camera that works, watching.</summary>
    private static async Task<TrialRig> WorkingAsync()
    {
        var rig = await TrialRig.WorkingAsync();
        rig.Enter(OperatingState.Watching);
        return rig;
    }

    /// <summary>The camera's module is ok, by the register and by a check of now.</summary>
    private static async Task AssertTheCameraIsWellAsync(TrialRig rig)
    {
        var well = PartHealth.Ok(DevicePart.CameraModule);
        Assert.That(rig.Module, Is.EqualTo(well), "before a check");
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.That(rig.Module, Is.EqualTo(well), "after a check");
    }
}
