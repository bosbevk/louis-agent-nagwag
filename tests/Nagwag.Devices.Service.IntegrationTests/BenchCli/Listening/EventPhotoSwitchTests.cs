using System.Diagnostics;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Listening;

/// <summary>
/// The real program with the person's switch on and off. The camera here only ever shows bytes that are no picture, or
/// nothing at all, so no window can open on the screen of whoever runs the tests.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EventPhotoSwitchTests
{
    private const string SomethingNoticed = "The Eye noticed something at ";
    private const string ByItself = "The photo by itself for the movement of ";

    /// <summary>
    /// Why a test runs on Windows alone. Elsewhere <c>EventPhotoTests</c> holds the same with a pretend screen.
    /// </summary>
    private const string OnlyWindowsOpens =
        "The real program shows photos on Windows only, so anywhere else it asks for none.";

    private static readonly string Presence = DeviceTool.MotionGetPresence.Wire();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>What a camera would never give, so no viewer is ever asked to open it.</summary>
    private static readonly byte[] NoPicture = [1, 2, 3, 4];

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// With the switch on, a movement of both sensors has the camera asked, and the screen says that and what became of
    /// the photo. The time to the next one is the person's own: here a second movement comes after their half a minute,
    /// well within the minute the program is committed with, and has the camera asked again.
    /// </summary>
    [Test]
    [Platform("Win", Reason = OnlyWindowsOpens)]
    public async Task TheRealProgram_OpensAPhoto_AndKeepsToThePersonsOwnTime()
    {
        await using var eye = await StartInAnAlertAsync();
        var prepared = await PrepareAsync("true", ("EventPhotos:Between", "00:00:30"));

        var written = await RunToItsEndAsync(prepared, exitCode: 0, async input =>
        {
            await MoveAsync(eye, movement: 1);
            await UntilAsync(() => ReadLog().Contains(ByItself), "The photo's line in the log");
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));

            // The next movement itself takes some eleven seconds more.
            await Task.Delay(TimeSpan.FromSeconds(21));
            await MoveAsync(eye, movement: 2);
            await UntilAsync(() => ReadLog().Split(ByItself).Length == 3, "The second photo's line in the log");
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(2));
            Assert.That(ReadLog(),
                Does.Match($@"\[INFO\] {ByItself}[\dT:.-]+Z: the camera was asked, but no photo arrived\."));
            // This plain screen writes nothing until the chat next does, so all that waited is one text with counts.
            Assert.That(written, Does.Match(@"\d\d:\d\d:\d\d Photos that didn't open since \d\d:\d\d:\d\d: 2\.\r?\n" +
                                            @" +The motion sensor and the radar noticed something 2 times since "));
            Assert.That(written, Does.Not.Contain("by itself").And.Not.Contain("open by themselves"));
        });
    }

    /// <summary>
    /// The chat ends within three seconds of the word for it, also in the middle of a photo by itself, and says nothing
    /// of that photo.
    /// </summary>
    [Test]
    [Platform("Win", Reason = OnlyWindowsOpens)]
    public async Task TheRealProgram_EndsInTime_InTheMiddleOfAPhoto()
    {
        await using var eye = await StartInAnAlertAsync();
        var held = eye.Camera.HoldNextPicture();
        var typed = 0L;

        await RunToItsEndAsync(await PrepareAsync("true"), exitCode: 0, async input =>
        {
            await MoveAsync(eye, movement: 1);
            await held.WaitAsync(Patience);
            typed = Stopwatch.GetTimestamp();
            await input.WriteLineAsync("exit");
        });

        var ended = Stopwatch.GetElapsedTime(typed);
        Assert.That(ended, Is.LessThan(TimeSpan.FromSeconds(3)));
        Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));
        Assert.That(ReadLog(), Does.Contain(SomethingNoticed).And.Not.Contain(ByItself));
    }

    /// <summary>
    /// Another Eye that a photo's look finds is said once, with nobody typing. The line typed after it finds the same
    /// and doesn't say it again: it doesn't run, and the chat ends.
    /// </summary>
    [Test]
    [Platform("Win", Reason = OnlyWindowsOpens)]
    public async Task TheRealProgram_SaysAnotherEyeOnce_WhenAPhotoFindsItFirst()
    {
        const string another = "Another Eye answers now, so I've stopped listening.";
        const string over = "This chat is over. What you just typed was not run.";
        await using var first = await StartInAnAlertAsync();
        var prepared = await PrepareAsync("true");

        var written = await RunToItsEndAsync(prepared, exitCode: 1, async input =>
        {
            await first.DisposeAsync();
            await using var second = await StartInAnAlertAsync(hasNoMotors: true);
            await MoveAsync(second, movement: 1);
            await UntilAsync(() => ReadLog().Contains("Another Eye answers now, so the listening stopped."),
                "The other Eye in the log");
            // The person is told a moment after the log is.
            await Task.Delay(TimeSpan.FromSeconds(1));
            // This word looks at no Eye, so what it is answered with is what the photo's look told.
            await input.WriteLineAsync("quiet");
            await input.WriteLineAsync("take a photo");
            await input.FlushAsync();
            await Task.Delay(TimeSpan.FromSeconds(2));
            Assert.That(second.Camera.PicturesAsked, Is.Zero);
        });

        Assert.Multiple(() =>
        {
            Assert.That(written.Split(another), Has.Length.EqualTo(2), written);
            Assert.That(written.Split(over), Has.Length.EqualTo(3), "Once for the word and once for the end.");
            Assert.That(written, Does.Not.Contain("Quiet now"));
            Assert.That(written.IndexOf(another, StringComparison.Ordinal),
                Is.LessThan(written.IndexOf(over, StringComparison.Ordinal)));
        });
    }

    /// <summary>
    /// Where no photo can be shown, a movement still has its line on the screen and the camera is never asked, though
    /// the switch is on. Here there is no place to keep one, and on Linux nothing that opens it either.
    /// </summary>
    [Test]
    public async Task WhereNoPhotoCanBeShown_AMovementHasItsLine_AndNoPictureIsAsked()
    {
        await using var eye = await StartInAnAlertAsync();
        var prepared = await PrepareAsync("true");
        prepared.Environment["LOCALAPPDATA"] = "no-full-path";

        var written = await RunToItsEndAsync(prepared, exitCode: 0, async input =>
        {
            await MoveAsync(eye, movement: 1);
            await UntilAsync(() => ReadLog().Contains(ByItself), "The line on the photo in the log");
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.PicturesAsked, Is.Zero);
            Assert.That(ReadLog(), Does.Contain("Z: not asked for, since no photo can be opened here."));
            Assert.That(written.Split("The motion sensor and the radar noticed something."), Has.Length.EqualTo(2),
                written);
        });
    }

    /// <summary>
    /// As the program is committed, and with a word nobody can read in the switch, the same movement is a line of the
    /// log and the camera is never asked. The log says which of the two it is, and the screen only that the switch
    /// can't be read.
    /// </summary>
    [TestCase(null, false, "Photos don't open by themselves here: that switch is off.")]
    [TestCase("maybe", true, "Photos don't open by themselves here: I can't read that switch, " +
                             "Pictures:OpenByThemselves.\nOnly the word true turns it on.")]
    public async Task SwitchedOff_NoPhoto_AndTheLineStillComes(string? word, bool onScreen, string said)
    {
        await using var eye = await StartInAnAlertAsync();

        var written = await RunToItsEndAsync(await PrepareAsync(word), exitCode: 0, async input =>
        {
            await MoveAsync(eye, movement: 1);
            // Far longer than a photo takes to be asked for.
            await Task.Delay(TimeSpan.FromSeconds(2));
            await input.WriteLineAsync("exit");
        });

        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.PicturesAsked, Is.Zero);
            Assert.That(ReadLog(), Does.Contain(SomethingNoticed).And.Not.Contain(ByItself));
            // The chat's screen ends each line as the system does.
            var opening = written.Split(Prompt)[0].ReplaceLineEndings("\n").TrimEnd();
            Assert.That(opening.EndsWith(said, StringComparison.Ordinal), Is.EqualTo(onScreen), written);
            Assert.That(ReadLog(), Does.Contain(said.ReplaceLineEndings(" ")));
        });
    }

    /// <summary>An Eye that senses nobody and lets a photo be asked for, whose camera gives no picture.</summary>
    private static Task<PretendEye> StartInAnAlertAsync(bool hasNoMotors = false) =>
        MovementStage.StartInAnAlertAsync(hasNoMotors, NoPicture);

    /// <summary>
    /// The program for the Eye that runs, with this word in the switch, or as committed, and with these other settings.
    /// </summary>
    private async Task<ProcessStartInfo> PrepareAsync(string? word, params (string Setting, string Value)[] others)
    {
        var accepted = (EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false));
        return word is null
            ? _chat.PrepareForTheEye([accepted, .. others])
            : _chat.PrepareForTheEye([accepted, (EventPhotoSwitch.Setting, word), .. others]);
    }

    /// <summary>Has both sensors notice somebody who came just now, and waits until the log has it.</summary>
    private async Task MoveAsync(PretendEye eye, int movement)
    {
        eye.Presence.Sense(Reading(someone: false));
        // Only after two asks was a no surely heard, and the radar's yes is news again ten seconds after its last one.
        await PassAsksAsync(eye, movement == 1 ? 2 : 11);
        eye.Presence.Sense(Reading(someone: true));
        await UntilAsync(() => ReadLog().Split(SomethingNoticed).Length == movement + 1,
            $"The line of movement {movement}");
        eye.Presence.Sense(Reading(someone: false));
    }

    /// <summary>All that is in the program's log by now, which it may still have open.</summary>
    private string ReadLog() => _chat.ReadLog();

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
            await Task.Delay(TimeSpan.FromMilliseconds(20), CancellationToken.None);
        }
    }

    /// <summary>What both sensors read, with someone four metres off or nobody.</summary>
    private static PresenceReading Reading(bool someone) =>
        new(new RadarReading(someone, someone ? 4 : 0), new HeatReading(someone));
}
