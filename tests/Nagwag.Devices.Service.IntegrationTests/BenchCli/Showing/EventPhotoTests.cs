using System.Diagnostics;
using System.Text;
using LouisAgent.Choices;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;
using Nagwag.Devices.Service.Settings;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// Beside a whole chat with a whole pretend Eye, a movement both sensors notice opens one photo on the person's own
/// screen. No model is asked for it and none ever hears of it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EventPhotoTests
{
    private const string SomethingNoticed = "The Eye noticed something at ";
    private const string AnotherEye = "Another Eye answers now, so the listening stopped.";
    private const string ByItself = "The photo by itself for the movement of ";

    /// <summary>What stands in the middle of the picture, and in no other text.</summary>
    private const string Middle = "an event photo nobody else has, long enough to be found";

    private static readonly string Presence = DeviceTool.MotionGetPresence.Wire();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>A small picture by its start and its end.</summary>
    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, .. Encoding.ASCII.GetBytes(Middle), 0xFF, 0xD9];

    /// <summary>
    /// Nobody there brings nothing. The first movement opens the very photo the camera took, the second one within the
    /// minute opens none, and no model was asked anything. What a model is sent later holds nothing of it either.
    /// </summary>
    [Test]
    public async Task TwoMovementsWithinAMinute_OpenOnePhoto_AndAskNoAi()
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
            await MoveAsync(eye, log, movement: 2);
            // Far longer than a photo takes here.
            await Task.Delay(TimeSpan.FromSeconds(2));

            Assert.Multiple(() =>
            {
                Assert.That(photos.Viewer.Given.Select(photo => photo.Jpeg), Is.EqualTo(new[] { Picture }));
                Assert.That(photos.Viewer.Given.Select(photo => photo.Path), Is.EqualTo(photos.Kept));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));
                Assert.That(log.Lines.Where(line => line.StartsWith(ByItself)),
                    Has.One.Items.And.All.EndsWith(": opened."));
                Assert.That(chat.Sent.All, Is.Empty, "no model was asked anything");
            });

            // Whatever the person writes after it, the model hears nothing of that photo.
            await chat.CallAsync(EyeCall.Pan(15));
            var path = photos.Viewer.Given.Single().Path;
            var sent = string.Join('\n', chat.Sent.All.SelectMany(request => request.Parts.Values));
            Assert.That(sent, Does.Contain("Go on."), "the person's line is among what is searched");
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
    /// A person who asks while a photo by itself hangs at the Eye gets theirs once that one gave up, and the Eye never
    /// has two asks at once. What didn't arrive is said, and isn't tried again.
    /// </summary>
    [Test]
    public async Task YourPhoto_DuringTheEventPhoto_StillOpens()
    {
        // Given up and let go before the Eye itself would call a camera that takes this long broken.
        Assert.That(EventPhotoLimits.Default.Time + EventPhotoLimits.Default.LetGo,
            Is.LessThan(new CameraOptions().CaptureDeadline),
            "a photo by itself must be given up, and the camera let go, before the Eye calls its camera broken");
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var held = eye.Camera.HoldNextPicture();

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
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(2));
                Assert.That(log.Lines, Has.One.StartsWith(ByItself).And
                    .One.EndsWith(": the camera was asked, but no photo arrived."));
            });
        });
    }

    /// <summary>
    /// When the Eye went away and another one answers at its address, its movement opens nothing. That is said once,
    /// and nothing it notices is written down any more. The same Eye come back is heard as ever, and opens a photo.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AnotherEye_AfterALostConnection_OpensNothing(bool isAnother)
    {
        using var photos = new PretendPhotos();
        var log = new LineLog();
        var first = await StartInAnAlertAsync();

        await BenchChat.RunAsync(photos, async chat =>
        {
            await using var listening = await ListenAsync(chat, first, log, EventPhotoLimits.Default);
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
            await Task.Delay(EventPhotoLimits.Default.Time);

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

    /// <summary>
    /// An Eye that senses nobody and lets a photo be asked for, in the one state that lasts whatever its sensors say.
    /// </summary>
    private static async Task<PretendEye> StartInAnAlertAsync(bool hasNoMotors = false)
    {
        var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
        eye.Camera.Show(Picture);
        await eye.RaiseAlertAsync();
        return eye;
    }

    /// <summary>Starts beside this chat what the program starts, on a health read of this Eye.</summary>
    private static async Task<EventListening> ListenAsync(BenchChat chat, PretendEye eye, LineLog log,
        EventPhotoLimits limits)
    {
        var opening = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
        Assert.That(opening.Health, Is.Not.Null, opening.Failure);
        return chat.Pack!.StartListening(opening, opensPhotos: true, limits, log);
    }

    /// <summary>Has both sensors notice somebody who came just now, and waits until the log has it.</summary>
    private static async Task MoveAsync(PretendEye eye, LineLog log, int movement)
    {
        eye.Presence.Sense(Reading(someone: false));
        // Only after two asks was a no surely heard, and the radar's yes is news again ten seconds after its last one.
        await PassAsksAsync(eye, movement == 1 ? 2 : 11);
        eye.Presence.Sense(Reading(someone: true));
        // Both came in one answer, so once its line is there all of the movement was heard.
        await UntilAsync(() => log.Lines.Count(line => line.StartsWith(SomethingNoticed)) == movement,
            $"The line of movement {movement}");
        eye.Presence.Sense(Reading(someone: false));
    }

    /// <summary>What a text holds that the AI may not have, for a photo kept at this path.</summary>
    private static List<string> FindLeaks(string sent, string path)
    {
        // A text inside JSON has its backslashes doubled, so a path is looked for by the names in it.
        (string Leak, string Sign)[] signs =
        [
            ("a link", "nagwag://"),
            ("the picture", Convert.ToBase64String(Picture)[8..40]),
            ("the picture as text", Middle),
            ("a path", Path.GetFileName(path)),
            ("a path", "pretend-photos-"),
            ("the Eye's sentence", "Taken at ")
        ];
        return
        [
            .. signs.Where(sign => sent.Contains(sign.Sign, StringComparison.OrdinalIgnoreCase))
                .Select(sign => sign.Leak).Distinct()
        ];
    }

    /// <summary>Waits until the Eye was asked about its sensors this many times more.</summary>
    private static Task PassAsksAsync(PretendEye eye, int more)
    {
        var enough = eye.Calls.CountOf(Presence) + more;
        return UntilAsync(() => eye.Calls.CountOf(Presence) >= enough, $"{more} more asks");
    }

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested) Assert.Fail($"{what} never came in {Patience}.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>What both sensors read, with someone four metres off or nobody.</summary>
    private static PresenceReading Reading(bool someone) =>
        new(new RadarReading(someone, someone ? 4 : 0), new HeatReading(someone));
}
