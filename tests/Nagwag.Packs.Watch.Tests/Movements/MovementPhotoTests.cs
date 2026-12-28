using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Tests.Noticing;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>
/// Which movement brings a photo by itself, how often, and what is kept of each: only one that both sensors noticed, at
/// most one a minute from when a photo reached the screen, and each taken once.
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

        Assert.That(rig.Uses, Is.EqualTo(new[] { new PhotoUse(both, PhotoEnd.Opened, both) }));
        Assert.That(rig.Screen.Handed, Has.Count.EqualTo(1));
    }

    /// <summary>When the second sensor comes later, the photo is still for the movement the first noticed.</summary>
    [Test]
    public async Task ASecondSensorThatJoins_OpensAPhoto_ForTheMovementsOwnTime()
    {
        await using var rig = new EventPhotosRig();
        rig.Photos.Hear(new Notice.Movement(EventPhotosRig.Began, NoticingSensors.Radar));
        rig.Clock.Advance(TimeSpan.FromSeconds(3));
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

        listening.Pass(60);
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at what was noticed");
        // One far later comes after whatever became of that.
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        var later = rig.Move();
        await rig.UntilAsync(() => rig.Uses.Any(use => use.MovementAt == later), "The later photo");

        Assert.That(rig.Uses.Select(use => use.MovementAt),
            Is.EqualTo(brings ? new[] { ListeningRig.At(1), later } : new[] { later }));
    }

    /// <summary>
    /// The minute runs from when a photo reached the screen, not from its movement: here that took five seconds.
    /// </summary>
    [Test]
    public async Task At59Point9Seconds_NoSecondPhoto_At60_One()
    {
        await using var rig = new EventPhotosRig();
        var first = EventPhotosRig.Began;
        rig.Camera = _ =>
        {
            if (rig.Asked == 1) rig.Clock.Advance(TimeSpan.FromSeconds(5));
            return Task.FromResult(EventPhotosRig.APhoto);
        };
        rig.Move();
        await rig.UntilUsedAsync(1);

        rig.Clock.Advance(TimeSpan.FromSeconds(59.9));
        rig.Move();
        // Only one can wait, so the next comes once this one was taken up.
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at the movement that came too soon");
        rig.Clock.Advance(TimeSpan.FromSeconds(0.1));
        var second = rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses.Select(use => use.MovementAt), Is.EqualTo(new[] { first, second }));
        Assert.That(second, Is.EqualTo(first.AddSeconds(65)));
        Assert.That(rig.HealthReads, Is.EqualTo(2), "the Eye isn't even asked how it is within the minute");
    }

    /// <summary>
    /// Each way a photo can end is told as itself, with the movement's own time, and is never tried again. The next
    /// movement brings another, since the minute runs only from a photo that opened.
    /// </summary>
    [TestCase(PhotoFailure.Refused, PhotoEnd.Refused)]
    [TestCase(PhotoFailure.CutOff, PhotoEnd.Refused)]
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
        var next = rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Uses[0], Is.EqualTo(new PhotoUse(moved, (PhotoEnd)end, moved.AddSeconds(2))));
            Assert.That(askedForTheFirst, Is.EqualTo(1));
            Assert.That(rig.Uses[1], Is.EqualTo(new PhotoUse(next, PhotoEnd.Opened, next)));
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
        Assert.That(rig.Uses.Single(),
            Is.EqualTo(new PhotoUse(EventPhotosRig.Began, PhotoEnd.Opened, EventPhotosRig.Began.AddSeconds(4))));
    }

    /// <summary>
    /// Of the movements that come while a photo runs the first one waits, and no other. It gets a photo when the one
    /// that ran failed, and none when that one opened, since it came before the minute was over.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AMovementWhileAPhotoRuns_WaitsItsTurn(bool opened)
    {
        await using var rig = new EventPhotosRig();
        var running = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Screen.Shows = _ => running.Task;
        var ran = rig.Move();
        await rig.UntilAsync(() => rig.Screen.Handed.Count == 1, "The photo at the screen");

        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        var waited = rig.Move();
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        rig.Move();
        // One that opens starts the minute, which would keep back a third that waited too.
        var why = opened ? null : "the viewer didn't open";
        rig.Screen.Shows = _ => Task.FromResult(why);
        running.SetResult(why);
        await rig.UntilUsedAsync(opened ? 1 : 2);
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The end of the waiting");
        // One far later comes after whatever became of those above.
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        var later = rig.Move();
        await rig.UntilAsync(() => rig.Uses.Any(use => use.MovementAt == later), "The later photo");

        Assert.That(rig.Uses.Select(use => use.MovementAt),
            Is.EqualTo(opened ? new[] { ran, later } : new[] { ran, waited, later }));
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
    /// The numbers a program runs with. A photo by itself has given up well before a person's own has, however short
    /// they make that wait, or theirs would never come once it stood behind one.
    /// </summary>
    [Test]
    public void TheProgramsOwnNumbers()
    {
        var limits = EventPhotoLimits.Default;

        Assert.That(limits, Is.EqualTo(new EventPhotoLimits(Between: TimeSpan.FromMinutes(1),
            Time: TimeSpan.FromSeconds(8), LetGo: TimeSpan.FromSeconds(1), End: TimeSpan.FromSeconds(1))));
        Assert.That(limits.Time + limits.LetGo, Is.LessThan(PhotoLimits.TimeRange.Least));
    }
}
