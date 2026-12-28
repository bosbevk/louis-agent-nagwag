using System.Collections.Concurrent;
using System.Diagnostics;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;
using Nagwag.Devices.Service.Settings;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// Beside a whole chat with a whole pretend Eye, a movement both sensors notice opens one photo on the person's own
/// screen. No model is asked for it and none ever hears of it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EventPhotoTests
{
    private const string AnotherEye = "Another Eye answers now, so the listening stopped.";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Nobody there brings nothing. The first movement opens the very photo the camera took. The second one is a new
    /// event to the Eye, but comes within the minute, so it has its line and opens none. No model was asked anything,
    /// and what one is sent later holds nothing of the photo.
    /// </summary>
    [Test]
    public async Task ANewEvent_WithinTheMinute_HasItsLine_AndNoPhoto()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var log = new LineLog();

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, eye, log, EventPhotoLimits.Default);
            await PassAsksAsync(eye, 5);
            Assert.That(eye.Camera.PicturesAsked, Is.Zero, "nobody is there yet");

            await MoveAsync(eye, log, movement: 1);
            await log.WaitForAsync(ByItself);
            var first = await ReadNewestEventAsync(eye);
            await MoveAsync(eye, log, movement: 2);
            // Far longer than a photo takes here.
            await Task.Delay(TimeSpan.FromSeconds(2));
            var second = await ReadNewestEventAsync(eye);

            Assert.Multiple(() =>
            {
                Assert.That(second!.EventId, Is.Not.EqualTo(first!.EventId), "the Eye took it for a new visit");
                Assert.That(log.Lines.Count(line => line.StartsWith(SomethingNoticed)), Is.EqualTo(2));
                Assert.That(photos.Viewer.Given.Select(photo => photo.Jpeg), Is.EqualTo(new[] { Picture }));
                Assert.That(photos.Viewer.Given.Select(photo => photo.Path), Is.EqualTo(photos.Kept));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));
                Assert.That(log.Lines.Where(line => line.StartsWith(ByItself)),
                    Has.One.Items.And.All.EndsWith(": opened."));
                Assert.That(chat.Sent.All, Is.Empty, "no model was asked anything");
            });

            // Whatever the person writes after it, the model hears nothing of that photo.
            var sent = await SendALineAsync(chat);
            var path = photos.Viewer.Given.Single().Path;
            Assert.That(FindLeaks(sent, path), Is.Empty);
            Assert.That(FindLeaks($"{sent} Taken at 2026-12-28T08:00:00Z, facing pan 0", path),
                Is.EqualTo(["the Eye's sentence"]));
            Assert.That(FindLeaks($"{sent} {Convert.ToBase64String(Picture)}", path), Is.EqualTo(["the picture"]));
            Assert.That(FindLeaks($"{sent} {Path.GetFileName(path)}", path), Is.EqualTo(["a path"]));
        });
    }

    /// <summary>
    /// A photo a person asks for opens at any time, also right after one that opened by itself, and it doesn't put off
    /// the next of those.
    /// </summary>
    [Test]
    public async Task APhotoYouAsk_OpensWithinTheMinute()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var shortMinute = EventPhotoLimits.Default with { Between = TimeSpan.FromSeconds(15) };

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, eye, log, shortMinute);
            await MoveAsync(eye, log, movement: 1);
            await log.WaitForAsync(ByItself);

            await Task.Delay(TimeSpan.FromSeconds(10));
            await chat.ShowPhotoAsync();
            Assert.That(photos.Viewer.Given, Has.Count.EqualTo(2));

            // It comes some eleven seconds from now: over fifteen after the first photo, under fifteen after theirs.
            await MoveAsync(eye, log, movement: 2);
            await UntilAsync(() => photos.Viewer.Given.Count == 3, "The next photo by itself");
        });
    }

    /// <summary>
    /// An ordinary photo that waited for a borrowed camera as long as it may, and then took as long as a real still
    /// may, still comes while the program waits for it, with half a second for its way. So does a close-up, which never
    /// waits for the camera, with a whole strip. No strip makes either later than that.
    /// </summary>
    [Test]
    public void APhotoAfterTheLongestWait_StillComesInTime()
    {
        var still = new StillSettings();
        var longestStill = new[] { still.WarmTimeout, still.ColdTimeout, still.FocusTimeout }.Max();
        var strip = StripLimits.Default;

        var latestCloseUp = CallersPace.WarmthDeadline + longestStill;
        var latest = CameraWork.LongestWaitForABorrowed + latestCloseUp;

        var inTime = PhotoLimits.Default.UntilAnswered - TimeSpan.FromSeconds(0.5);
        Assert.Multiple(() =>
        {
            Assert.That(latest, Is.LessThan(inTime), "a photo");
            Assert.That(strip.LatestEnd, Is.LessThanOrEqualTo(latest), "a strip after any photo");
            Assert.That(strip.FindWaitAfter(latest), Is.Null, "a strip after the slowest photo");
            Assert.That(latestCloseUp + strip.FindWaitAfter(latestCloseUp), Is.LessThan(inTime), "a close-up");
        });
    }

    /// <summary>
    /// A person asks while the camera takes as long as it may over a photo by itself. Theirs waits its turn, and both
    /// photos open.
    /// </summary>
    [Test]
    public async Task YourPhoto_DuringTheEventPhoto_StillOpens()
    {
        // The turn is kept until the Eye itself has given up on a camera that takes this long.
        Assert.That(PhotoLimits.Default.UntilAnswered, Is.GreaterThan(new CameraOptions().CaptureDeadline),
            "an ask must wait longer for its answer than the Eye waits for its camera");
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var held = eye.Camera.HoldNextPicture(TimeSpan.FromSeconds(9));

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, eye, log, EventPhotoLimits.Default);
            await MoveAsync(eye, log, movement: 1);
            await held.WaitAsync(Patience);
            var own = chat.ShowPhotoAsync();
            await Task.Delay(TimeSpan.FromSeconds(2));
            var askedMeanwhile = eye.Camera.PicturesAsked;

            var shown = await own;

            Assert.Multiple(() =>
            {
                Assert.That(askedMeanwhile, Is.EqualTo(1), "theirs waits its turn");
                Assert.That(shown.Read, Does.StartWith("The photo was handed to the person's screen."));
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(2));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(2));
                Assert.That(log.Lines.Single(line => line.StartsWith(ByItself)), Does.EndWith(": opened."));
            });
        });
    }

    /// <summary>
    /// When the Eye went away and another one answers at its address, its movement opens nothing. That is written down
    /// and told once, and nothing it notices is any more. The same Eye come back is heard as ever, and opens a photo.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AnotherEye_AfterALostConnection_OpensNothing(bool isAnother)
    {
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var told = new ConcurrentQueue<News>();
        await using var first = await StartInAnAlertAsync();

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, first, log, EventPhotoLimits.Default, told.Enqueue);
            await PassAsksAsync(first, 2);
            await first.DisposeAsync();
            await log.WaitForAsync("No reading of the motion sensor and the radar since ");

            // One that can't turn is another Eye than the one the chat opened with.
            await using var second = await StartInAnAlertAsync(hasNoMotors: isAnother);
            await log.WaitForAsync("There are readings of the motion sensor and the radar again, since ");
            await MoveAsync(second, log, movement: 1);
            await log.WaitForAsync(isAnother ? AnotherEye : ByItself);
            if (!isAnother)
            {
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                return;
            }

            // Long enough for a listening that went on to take the next as a movement of its own.
            var lines = log.Lines.Count;
            await Task.Delay(TimeSpan.FromSeconds(11));
            second.Presence.Sense(Reading(someone: true));
            await Task.Delay(TimeSpan.FromSeconds(3));
            Assert.Multiple(() =>
            {
                Assert.That(second.Camera.PicturesAsked, Is.Zero);
                Assert.That(photos.Viewer.Given, Is.Empty);
                Assert.That(log.Lines, Has.Count.EqualTo(lines), "nothing more is written down");
                Assert.That(told.Count(news => news.Kind == EyeNews.AnotherEye), Is.EqualTo(1));
                Assert.That(told.Last().Kind, Is.EqualTo(EyeNews.AnotherEye), "nothing more is told either");
            });
        });
    }

    /// <summary>
    /// The end of the chat in the middle of a photo by itself comes within its three seconds. No window opens after it,
    /// no photo is kept and nothing counts as used.
    /// </summary>
    [Test]
    public async Task TheChatEnds_DuringAnEventPhoto_NothingOpensAfterwards()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var held = eye.Camera.HoldNextPicture();

        await BenchChat.RunAsync(photos, async chat =>
        {
            var listening = await ListenAsync(chat, eye, log, EventPhotoLimits.Default);
            await MoveAsync(eye, log, movement: 1);
            await held.WaitAsync(Patience);

            var began = Stopwatch.GetTimestamp();
            await listening.DisposeAsync();
            var took = Stopwatch.GetElapsedTime(began);
            // Longer than the photo had left.
            await Task.Delay(PhotoLimits.Default.UntilAnswered);

            Assert.Multiple(() =>
            {
                Assert.That(took, Is.LessThan(TimeSpan.FromSeconds(3)));
                Assert.That(photos.Viewer.Given, Is.Empty);
                Assert.That(photos.Kept, Is.Empty);
                Assert.That(log.Lines, Has.None.StartsWith(ByItself));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));
            });
        });
    }
}
