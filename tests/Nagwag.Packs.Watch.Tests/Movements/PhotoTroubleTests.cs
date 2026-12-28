using System.Diagnostics;
using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>
/// Whatever goes wrong around a photo by itself costs that photo at most: the next movement still gets one, and the
/// end comes in time. Where the camera isn't asked nothing is told as used, and the log says why.
/// </summary>
public sealed class PhotoTroubleTests
{
    /// <summary>Longer than the end may take, and far shorter than what hangs in these tests.</summary>
    private static readonly TimeSpan InTime = TimeSpan.FromSeconds(3);

    /// <summary>A screen that fails, with words or by throwing, costs that photo alone.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AScreenThatFails_IsTold_AndTheNextPhotoOpens(bool throws)
    {
        await using var rig = new EventPhotosRig();
        rig.Screen.Shows = _ => throws
            ? throw new IOException(@"no space on C:\somewhere\of\a\person")
            : Task.FromResult<string?>("their viewer didn't open");
        rig.Move();
        await rig.UntilUsedAsync(1);

        rig.Screen.Shows = _ => Task.FromResult<string?>(null);
        rig.Clock.Advance(rig.Limits.Between);
        rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses.Select(use => use.End), Is.EqualTo(new[] { PhotoEnd.CouldntOpen, PhotoEnd.Opened }));
        Assert.That(rig.Log.Lines.Select(line => line.Text), Has.None.Contains("person").And.None.Contains("viewer"));
    }

    /// <summary>
    /// A fault nobody thought of, wherever it comes, is one line with its kind alone, and the next movement still
    /// brings a photo.
    /// </summary>
    [Test]
    public async Task AFaultOfOurOwn_CostsThatPhotoAlone()
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ => throw new InvalidOperationException("words that may name a file");
        rig.Move();
        await rig.UntilAsync(() => rig.Log.Lines.Count > 0, "The line of the fault");

        rig.Camera = _ => Task.FromResult(EventPhotosRig.APhoto);
        rig.Clock.Advance(rig.Limits.Between);
        rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Log.Lines[0].Text, Is.EqualTo("The photo by itself for the movement of " +
            "2027-01-10T18:00:00.000Z was lost to a fault of our own (InvalidOperationException)."));
        Assert.That(rig.Uses.Single().End, Is.EqualTo(PhotoEnd.Opened));
    }

    /// <summary>
    /// On a full disk neither the use nor the line about its fault can be kept. The minute still counts from that
    /// photo, so it never lets a stream of windows open.
    /// </summary>
    [Test]
    public async Task AUseThatCantBeKept_EndsNothing_AndTheMinuteStillCounts()
    {
        await using var rig = new EventPhotosRig(onUse: () => throw new IOException("the disk is full"),
            log: new FullLog());
        var first = rig.Move();
        await rig.UntilUsedAsync(1);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        rig.Move();
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at the one that came too soon");
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        var second = rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses.Select(use => use.MovementAt), Is.EqualTo(new[] { first, second }));
    }

    /// <summary>Where no photo can be opened, neither the camera nor the Eye's health is asked.</summary>
    [Test]
    public async Task WhereNoPhotoCanOpen_TheCameraIsNotAsked()
    {
        await using var rig = new EventPhotosRig();
        rig.Screen.Reason = "Photos open only on Windows.";
        rig.Move();

        await rig.UntilAsync(() => rig.Log.Lines.Count > 0, "The line that says why");
        AssertNotAsked(rig, "since no photo can be opened here");
        Assert.That(rig.HealthReads, Is.Zero);
    }

    /// <summary>One whose time went by behind a person's own photo used nothing, so it isn't told as used.</summary>
    [Test]
    public async Task WhenItsTurnNeverComes_NothingIsToldAsUsed()
    {
        await using var rig = new EventPhotosRig();
        rig.NeverAsked = (PhotoFailure.TimedOut, AfterTheLook: false);
        rig.Move();

        await rig.UntilAsync(() => rig.Log.Lines.Count > 0, "The line that says why");
        AssertNotAsked(rig, "since its time was over before its turn came");
    }

    /// <summary>
    /// An Eye that doesn't say its camera is pretend gets no photo, one nobody could read now or when the chat opened
    /// neither. The listening goes on, so once it does say so the next movement brings a photo.
    /// </summary>
    [TestCase("no camera in its list", "since the Eye doesn't say that its camera is a pretend one")]
    [TestCase("no list", "since the Eye doesn't say that its camera is a pretend one")]
    [TestCase("unread", "since the Eye's health couldn't be read")]
    public async Task AnEyeThatIsntSurelyPretend_GetsNoPhoto(string kind, string why)
    {
        var said = kind switch
        {
            "unread" => HealthRead.Unread(new TimeoutException()),
            "no list" => EventPhotosRig.HealthWith([]),
            _ => EventPhotosRig.HealthWith([DevicePart.HeadPosition])
        };
        // The same Eye all the while, or it would be another one that answers.
        await using var rig = new EventPhotosRig(opening: said.Health is null ? null : said);
        rig.Health = () => Task.FromResult(said);
        rig.Move();

        await rig.UntilAsync(() => rig.Log.Lines.Count > 0, "The line that says why");
        AssertNotAsked(rig, why);
        Assert.That(rig.Photos.AnotherEye.IsCompleted, Is.False);
        if (said.Health is not null) return;

        rig.Health = () => Task.FromResult(rig.Healthy());
        rig.Move();
        await rig.UntilUsedAsync(1);
    }

    /// <summary>With no health at the opening nobody can say later that this is the same Eye.</summary>
    [Test]
    public async Task WhenTheOpeningReadFailed_NoPhotoOpens_AndTheListeningGoesOn()
    {
        await using var rig = new EventPhotosRig(opening: HealthRead.Unread(new TimeoutException()));
        rig.Move();

        await rig.UntilAsync(() => rig.Log.Lines.Count > 0, "The line that says why");
        AssertNotAsked(rig, "since nobody could read which Eye this is when the chat opened");
        Assert.That(rig.Photos.AnotherEye.IsCompleted, Is.False);
    }

    /// <summary>
    /// Another Eye than the one the chat opened with ends the photos for good, says so once, and says it to whoever
    /// listens.
    /// </summary>
    [Test]
    public async Task AnotherEye_EndsThePhotos_AndIsSaidOnce()
    {
        await using var rig = new EventPhotosRig();
        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith([DevicePart.CameraModule]));
        rig.Move();
        await rig.Photos.AnotherEye.WaitAsync(TimeSpan.FromSeconds(20));

        rig.Health = () => Task.FromResult(rig.Healthy());
        rig.Move();
        // Long enough for a loop that went on to have taken that one.
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(rig.Asked, Is.Zero);
        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.EqualTo(new[]
        {
            "Another Eye answers now, so the listening stopped. This chat notices nothing more, so open it again."
        }));
    }

    /// <summary>
    /// The end in the middle of a photo comes at once, and nothing opens or is told afterwards: while the Eye is asked
    /// how it is, while its camera is asked, between its two tries, in the second one, and while the screen has the
    /// photo.
    /// </summary>
    [TestCase("health")]
    [TestCase("camera")]
    [TestCase("between the tries")]
    [TestCase("second try")]
    [TestCase("screen")]
    public async Task TheEnd_InTheMiddleOfAPhoto_OpensAndTellsNothing(string where)
    {
        var rig = new EventPhotosRig();
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (where == "health") rig.Health = () => HoldAsync<HealthRead>(held, CancellationToken.None);
        if (where == "camera") rig.Camera = stop => HoldAsync<EyePhoto>(held, stop);
        if (where is "between the tries" or "second try")
            rig.Camera = stop =>
            {
                if (rig.Asked == 2) return HoldAsync<EyePhoto>(held, stop);
                if (where == "between the tries")
                    rig.Health = () => HoldAsync<HealthRead>(held, CancellationToken.None);
                throw new PhotoFailedException(PhotoFailure.CutOff);
            };
        if (where == "screen") rig.Screen.Shows = stop => HoldAsync<string?>(held, stop);
        rig.Move();
        await held.Task.WaitAsync(TimeSpan.FromSeconds(20));

        var began = Stopwatch.GetTimestamp();
        await rig.DisposeAsync();
        var took = Stopwatch.GetElapsedTime(began);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.Multiple(() =>
        {
            Assert.That(took, Is.LessThan(TimeSpan.FromSeconds(0.9)), "none of these had to be left behind");
            Assert.That(rig.Uses, Is.Empty);
            Assert.That(rig.Log.Lines, Is.Empty);
            Assert.That(rig.Screen.Handed, Has.Count.EqualTo(where == "screen" ? 1 : 0));
        });
    }

    /// <summary>The end in the pause between two looks comes at once too, with no line and no other look.</summary>
    [Test]
    public async Task TheEnd_BetweenTwoLooks_ComesAtOnce()
    {
        var rig = new EventPhotosRig();
        rig.MoveWithNoNewEvent();
        await rig.UntilPausedAsync(1);

        var began = Stopwatch.GetTimestamp();
        await rig.DisposeAsync();
        var took = Stopwatch.GetElapsedTime(began);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(took, Is.LessThan(TimeSpan.FromSeconds(0.9)));
        Assert.That(rig.HealthReads, Is.EqualTo(1));
        Assert.That(rig.Log.Lines, Is.Empty);
    }

    /// <summary>
    /// A look that breaks, or one that can't be written down, costs that movement its photo at most. The looking for
    /// the next one goes on, and another Eye still ends the photos though no line can say so.
    /// </summary>
    [Test]
    public async Task ALookThatBreaks_OrCantBeWritten_EndsNothing()
    {
        await using var rig = new EventPhotosRig(log: new FullLog());
        rig.Health = () => throw new InvalidOperationException("words that may name a file");
        rig.Move();
        await rig.UntilAsync(() => rig.HealthReads == 1 && !rig.Photos.HasOneWaiting, "The look that breaks");

        rig.Health = () => Task.FromResult(HealthRead.Unread(new TimeoutException()));
        rig.Move();
        await rig.UntilAsync(() => rig.HealthReads == 2 && !rig.Photos.HasOneWaiting, "The look with no line");

        rig.Health = () => Task.FromResult(rig.Healthy());
        rig.Move();
        await rig.UntilUsedAsync(1);

        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith([DevicePart.CameraModule]));
        rig.Clock.Advance(rig.Limits.Between);
        rig.Move();
        await rig.Photos.AnotherEye.WaitAsync(TimeSpan.FromSeconds(20));
    }

    /// <summary>
    /// A photo that comes just as the chat ends is never handed to the screen, though the camera took no notice of the
    /// end.
    /// </summary>
    [Test]
    public async Task APhotoThatComesAfterTheEnd_NeverReachesTheScreen()
    {
        var rig = new EventPhotosRig();
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var photo = new TaskCompletionSource<EyePhoto>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Camera = _ =>
        {
            asked.SetResult();
            return photo.Task;
        };
        rig.Move();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(20));

        var ending = rig.DisposeAsync();
        photo.SetResult(EventPhotosRig.APhoto);
        await ending;

        Assert.That(rig.Screen.Handed, Is.Empty);
        Assert.That(rig.Uses, Is.Empty);
    }

    /// <summary>A viewer that blocks its thread for ever is left behind, so the chat still ends in time.</summary>
    [Test]
    public async Task AViewerThatNeverComesBack_DoesNotHoldTheEnd()
    {
        var rig = new EventPhotosRig();
        using var blocked = new ManualResetEventSlim();
        rig.Screen.Shows = _ =>
        {
            blocked.Wait(TimeSpan.FromSeconds(30));
            return Task.FromResult<string?>(null);
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Screen.Handed.Count == 1, "The photo at the screen");

        var began = Stopwatch.GetTimestamp();
        await rig.DisposeAsync();
        var took = Stopwatch.GetElapsedTime(began);
        blocked.Set();

        Assert.That(took, Is.InRange(TimeSpan.FromSeconds(0.9), InTime));
    }

    /// <summary>The camera wasn't asked, nothing opened or counts as used, and the log says why in one line.</summary>
    private static void AssertNotAsked(EventPhotosRig rig, string why) => Assert.Multiple(() =>
    {
        Assert.That(rig.Asked, Is.Zero);
        Assert.That(rig.Screen.Handed, Is.Empty);
        Assert.That(rig.Uses, Is.Empty);
        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.EqualTo(new[]
        {
            $"The photo by itself for the movement of 2027-01-10T18:00:00.000Z: not asked for, {why}."
        }));
    });

    /// <summary>Says that it was reached, and then holds on until it is told to stop, or for good.</summary>
    private static async Task<T> HoldAsync<T>(TaskCompletionSource reached, CancellationToken stop)
    {
        reached.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, stop);
        throw new InvalidOperationException();
    }
}
