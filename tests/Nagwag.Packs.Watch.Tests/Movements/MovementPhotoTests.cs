using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Tests.Noticing;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>
/// Which movement brings a photo by itself, how often, and what is kept of each: only one that both sensors noticed,
/// and none in the minute after the camera was asked for another, however that ended.
/// </summary>
public sealed class MovementPhotoTests
{
    /// <summary>One that one sensor alone noticed, and everything that is no movement, brings nothing.</summary>
    [Test]
    public async Task OnlyAMovementOfBothSensors_OpensAPhoto()
    {
        await using var rig = new EventPhotosRig();
        var now = EventPhotosRig.Began;

        rig.Photos.Hear(new Notice.Movement(now, NoticingSensors.Radar));
        rig.Photos.Hear(new Notice.Movement(now, NoticingSensors.MotionSensor));
        rig.Photos.Hear(new Notice.CantHear(now, NoticingSensors.MotionSensor | NoticingSensors.Radar));
        rig.Photos.Hear(new Notice.HeardAgain(now, NoticingSensors.MotionSensor | NoticingSensors.Radar));
        rig.Photos.Hear(new Notice.Gap(now, now, NoticingSensors.MotionSensor | NoticingSensors.Radar));
        // Told apart by its time, so what opens below is known to be this one.
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        var both = rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Uses, Is.EqualTo(new[] { new PhotoUse(both, PhotoEnd.Opened, Tries: 1, both) }));
        Assert.That(rig.Screen.Handed, Has.Count.EqualTo(1));
    }

    /// <summary>A photo that opened by itself is the one "show it" opens again. One that couldn't open isn't.</summary>
    [TestCase(null, true)]
    [TestCase("The viewer didn't open.", false)]
    public async Task ThePhotoThatOpened_IsTheNewest(string? whyNot, bool isNewest)
    {
        await using var rig = new EventPhotosRig();
        rig.Screen.Shows = _ => Task.FromResult(whyNot);

        rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Newest.Last?.Photo.Photo, isNewest ? Is.SameAs(rig.Screen.Handed.Single()) : Is.Null);
    }

    /// <summary>When the second sensor comes later, the photo is still for the movement the first noticed.</summary>
    [Test]
    public async Task ASecondSensorThatJoins_OpensAPhoto_ForTheMovementsOwnTime()
    {
        await using var rig = new EventPhotosRig();
        rig.Photos.Hear(new Notice.Movement(EventPhotosRig.Began, NoticingSensors.Radar));
        rig.Clock.Advance(TimeSpan.FromSeconds(3));
        rig.OpenAnEvent();
        rig.Photos.Hear(new Notice.Joined(EventPhotosRig.Began, NoticingSensors.MotionSensor));
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Uses.Single().MovementAt, Is.EqualTo(EventPhotosRig.Began));
        Assert.That(rig.Uses.Single().EndedAt, Is.EqualTo(EventPhotosRig.Began.AddSeconds(3)));
    }

    /// <summary>
    /// With a whole listening before it, sixty seconds of nobody bring no photo, and neither does one sensor alone or a
    /// second one that comes too late to be the same movement.
    /// </summary>
    [TestCase("nobody", false)]
    [TestCase("the radar", false)]
    [TestCase("the motion sensor", false)]
    [TestCase("both at once", true)]
    [TestCase("the second after 3 s", true)]
    [TestCase("the second after 3.1 s", false)]
    public async Task OfAWholeListening_OnlyBothSensorsBringAPhoto(string noticed, bool brings)
    {
        await using var rig = new EventPhotosRig();
        await using var listening = new ListeningRig(now => (noticed, now) switch
        {
            ("the radar" or "the second after 3 s" or "the second after 3.1 s", 1) => Reply.RadarYes,
            ("the motion sensor", 1) => Reply.Yes,
            ("both at once", 1) => Reply.BothYes,
            ("the second after 3 s", 4) => Reply.Yes,
            ("the second after 3.1 s", 4) => Reply.Yes.Late(0.1),
            _ => Reply.No
        });
        listening.OnTold = rig.Photos.Hear;
        // The Eye opens its event for whatever it was, so nothing but the notice decides here.
        rig.OpenAnEvent();

        listening.Pass(60);
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at what was noticed");
        // Nothing waits any more once its photo has begun, and one that ends after the clock moved holds back the next.
        if (brings) await rig.UntilUsedAsync(1);
        // One far later comes after whatever became of that.
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        var later = rig.Move();
        await rig.UntilAsync(() => rig.Uses.Any(use => use.MovementAt == later), "The later photo");

        Assert.That(rig.Uses.Select(use => use.MovementAt),
            Is.EqualTo(brings ? new[] { ListeningRig.At(1), later } : new[] { later }));
    }

    /// <summary>
    /// The minute runs from the end of a photo, not from its movement: here that took five seconds. It is the same for
    /// one that opened, one that failed in any way and one a fault of our own lost, or a camera that fails would be
    /// asked again and again.
    /// </summary>
    [TestCase("opened")]
    [TestCase("refused")]
    [TestCase("didn't arrive")]
    [TestCase("couldn't be opened")]
    [TestCase("a fault")]
    public async Task At59Point9Seconds_NoSecondPhoto_At60_One(string end)
    {
        await using var rig = new EventPhotosRig();
        var first = EventPhotosRig.Began;
        rig.Camera = _ =>
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(5));
            return end switch
            {
                "refused" => throw new PhotoFailedException(PhotoFailure.Refused),
                "didn't arrive" => throw new PhotoFailedException(PhotoFailure.TimedOut),
                "a fault" => throw new InvalidOperationException(),
                _ => Task.FromResult(EventPhotosRig.APhoto)
            };
        };
        if (end == "couldn't be opened") rig.Screen.Shows = _ => Task.FromResult<string?>("their viewer didn't open");
        rig.Move();
        await rig.UntilSaidAsync(1);
        rig.Camera = _ => Task.FromResult(EventPhotosRig.APhoto);

        rig.Clock.Advance(TimeSpan.FromSeconds(59.9));
        rig.Move();
        // Only one can wait, so the next comes once this one was taken up.
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at the movement that came too soon");
        rig.Clock.Advance(TimeSpan.FromSeconds(0.1));
        var second = rig.Move();
        await rig.UntilAsync(() => rig.Uses.Any(use => use.MovementAt == second), "The photo after the minute");

        // A fault of our own is a line of the log, and is told as no use.
        Assert.That(rig.Uses.Select(use => use.MovementAt),
            Is.EqualTo(end == "a fault" ? new[] { second } : new[] { first, second }));
        Assert.That(second, Is.EqualTo(first.AddSeconds(65)));
        Assert.That(rig.HealthReads, Is.EqualTo(2), "the Eye isn't even asked how it is within the minute");
    }

    /// <summary>
    /// Each way a photo can fail is told as itself, with the movement's own time, and is never tried again. The next
    /// movement brings another once the minute is over.
    /// </summary>
    [TestCase(PhotoFailure.Refused, PhotoEnd.Refused)]
    [TestCase(PhotoFailure.Gone, PhotoEnd.DidntArrive)]
    [TestCase(PhotoFailure.EyeLost, PhotoEnd.DidntArrive)]
    [TestCase(PhotoFailure.TimedOut, PhotoEnd.DidntArrive)]
    [TestCase(PhotoFailure.TooBig, PhotoEnd.DidntArrive)]
    [TestCase(PhotoFailure.NotAPhoto, PhotoEnd.DidntArrive)]
    public async Task AFailedPhoto_IsSaid_AndTakenOnce(PhotoFailure why, object end)
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ =>
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(2));
            throw new PhotoFailedException(why, "the Eye's own words");
        };
        var moved = rig.Move();
        await rig.UntilUsedAsync(1);
        var askedForTheFirst = rig.Asked;

        rig.Camera = _ => Task.FromResult(EventPhotosRig.APhoto);
        rig.Clock.Advance(rig.Limits.Between);
        var next = rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Uses[0], Is.EqualTo(new PhotoUse(moved, (PhotoEnd)end, Tries: 1, moved.AddSeconds(2))));
            Assert.That(askedForTheFirst, Is.EqualTo(1));
            Assert.That(rig.Uses[1], Is.EqualTo(new PhotoUse(next, PhotoEnd.Opened, Tries: 1, next)));
            Assert.That(rig.Screen.Handed, Has.Count.EqualTo(1));
            Assert.That(rig.Log.Lines.Select(line => line.Text), Has.None.Contains("own words"));
        });
    }

    /// <summary>A photo counts as opened once the screen took it, and not a moment before.</summary>
    [Test]
    public async Task ThePhoto_IsKeptAsOpened_OnlyOnceTheScreenTookIt()
    {
        await using var rig = new EventPhotosRig();
        var answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Screen.Shows = _ => answer.Task;
        rig.Move();
        await rig.UntilAsync(() => rig.Screen.Handed.Count == 1, "The photo at the screen");
        // Long enough for a use that didn't wait for the screen to be told.
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        var tooSoon = rig.Uses;

        rig.Clock.Advance(TimeSpan.FromSeconds(4));
        answer.SetResult(null);
        await rig.UntilUsedAsync(1);

        Assert.That(tooSoon, Is.Empty);
        Assert.That(rig.Uses.Single(), Is.EqualTo(
            new PhotoUse(EventPhotosRig.Began, PhotoEnd.Opened, Tries: 1, EventPhotosRig.Began.AddSeconds(4))));
    }

    /// <summary>
    /// Of the movements that come while a photo runs the first one waits, and no other. It gets a photo when the camera
    /// wasn't asked for the one that ran, and none when it was, since then it came before the minute was over.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AMovementWhileAPhotoRuns_WaitsItsTurn(bool wasAsked)
    {
        await using var rig = new EventPhotosRig();
        var running = new TaskCompletionSource<HealthRead>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Health = () => running.Task;
        var ran = rig.Move();
        await rig.UntilAsync(() => rig.HealthReads == 1, "The look at the Eye");

        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        var waited = rig.Move();
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        rig.Move();
        rig.Health = () => Task.FromResult(rig.Healthy());
        // The first photo opened starts the minute, which would keep back a third that waited too.
        running.SetResult(wasAsked ? rig.Healthy() : HealthRead.Unread(new TimeoutException()));
        await rig.UntilUsedAsync(1);
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The end of the waiting");
        // One far later comes after whatever became of those above.
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        var later = rig.Move();
        await rig.UntilAsync(() => rig.Uses.Any(use => use.MovementAt == later), "The later photo");

        Assert.That(rig.Uses.Select(use => use.MovementAt),
            Is.EqualTo(new[] { wasAsked ? ran : waited, later }));
    }

    /// <summary>
    /// Whoever tells of a movement never waits for its photo, however long that takes, or the next movement would be
    /// missed.
    /// </summary>
    [Test]
    public async Task HearingAMovement_WaitsForNoPhoto()
    {
        await using var rig = new EventPhotosRig();
        using var blocked = new ManualResetEventSlim();
        rig.Screen.Shows = _ =>
        {
            blocked.Wait(TimeSpan.FromSeconds(30));
            return Task.FromResult<string?>(null);
        };

        var heard = Task.Run(() =>
        {
            for (var movement = 0; movement < 5; movement++) rig.Move();
        });
        var inTime = await Task.WhenAny(heard, Task.Delay(TimeSpan.FromSeconds(5))) == heard;
        blocked.Set();

        Assert.That(inTime, Is.True);
    }

    /// <summary>
    /// The numbers a program runs with. A photo by itself gives the camera's turn back before a person stops waiting
    /// for it, however short they make that wait, or theirs would never come once it stood behind one.
    /// </summary>
    [Test]
    public void TheProgramsOwnNumbers()
    {
        var limits = EventPhotoLimits.Default;

        Assert.That(limits, Is.EqualTo(new EventPhotoLimits(Between: TimeSpan.FromMinutes(1),
            LookEvery: TimeSpan.FromSeconds(1), LookFor: TimeSpan.FromSeconds(3),
            UntilAsked: TimeSpan.FromSeconds(8), Try: TimeSpan.FromSeconds(15), End: TimeSpan.FromSeconds(1))));
        var held = limits.UntilAsked + PhotoLimits.Default.UntilAnswered;
        Assert.That(held, Is.LessThan(PhotoLimits.TurnWaitRange.Least));
    }
}
