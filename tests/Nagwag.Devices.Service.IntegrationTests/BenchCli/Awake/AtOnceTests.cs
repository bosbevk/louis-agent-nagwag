using System.Diagnostics;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake;

/// <summary>
/// The watch as the program runs it: somebody stays, and one look follows the other at once, beside the person who
/// reads and types.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class AtOnceTests
{
    /// <summary>Somebody who goes on moving is told of look after look.</summary>
    [Test]
    public Task SomebodyWhoStays_IsFollowedOverSeveralLooks() => WatchAsync(new Looks(), async stage =>
    {
        await UntilAsync(() => stage.Woken.Lines.Count >= 3, "What three looks say");

        // Read once, since the looks go on and each adds a line.
        var lines = stage.Woken.Lines;
        // Only the first line of the visit asks, since nobody new came.
        Assert.That(lines.Select(line => line.EndsWith(Offer, StringComparison.Ordinal)),
            Is.EqualTo(lines.Select((_, at) => at == 0)));
        Assert.That(lines, Is.Unique);
    });

    /// <summary>Who came is on the screen while the AI still looks for its words, which then follow.</summary>
    [Test]
    public Task WhoCame_IsToldWhileTheAiStillThinks()
    {
        var thought = new TaskCompletionSource();
        var looks = new Looks { SaysSomethingNewOnce = true, WordsAfter = thought.Task };
        return WatchAsync(looks, async stage =>
        {
            await UntilAsync(() => stage.Woken.Lines.Any(line => line.Contains(ManOneIsThere)),
                "What the program says");
            var atOnce = stage.Woken.Lines.Single();
            thought.SetResult();
            await UntilAsync(() => stage.Woken.Lines.Any(line => line.Contains("post 1")), "What the AI says");

            Assert.That(atOnce, Does.Contain(ManOneIsThere).And.EndsWith(Offer));
        });
    }

    /// <summary>Looks that find nothing new still show now and then that the watching goes on.</summary>
    [Test]
    public Task SomebodyWhoStaysAsTheyWere_IsSaidToBeStillThere() =>
        WatchAsync(new Looks { SaysSomethingNewOnce = true }, async stage =>
        {
            await UntilAsync(() => stage.Woken.Lines.Any(IsStillLooking), "That he is still looking");

            Assert.That(stage.Woken.Lines.Count(IsStillLooking), Is.EqualTo(1));
        }, stillLookingEvery: "00:00:10");

    private static bool IsStillLooking(string line) => line.Contains("I looked:", StringComparison.Ordinal);

    /// <summary>A question typed while a look runs is answered then, and not after the looks.</summary>
    [Test]
    public Task AQuestionInTheMiddle_IsAnsweredAtOnce()
    {
        var held = new TaskCompletionSource();
        var looks = new Looks { Held = (2, held.Task) };
        return WatchAsync(looks, async stage =>
        {
            await UntilAsync(() => looks.IsHolding, "The second look");
            stage.Model.AddWords("He is at the gate.");

            var sent = stage.Woken.Type("who is it?");
            await stage.Chat.SayAsync(sent!).WaitAsync(TimeSpan.FromSeconds(10));
            var answeredWhileItLooked = looks.IsHolding && !held.Task.IsCompleted;
            held.SetResult();

            Assert.That(answeredWhileItLooked, Is.True);
        });
    }

    /// <summary>
    /// Yes opens the photo that was offered on the screen, though the camera took newer ones since that nobody read of.
    /// </summary>
    [Test]
    public Task Yes_OpensThePhotoThatWasOffered_NotANewerOne()
    {
        var looks = new Looks { SaysSomethingNewOnce = true };
        return WatchAsync(looks, async stage =>
        {
            await UntilAsync(() => stage.Woken.Lines.Any(line => line.Contains("post 1")),
                "What the AI says of the first look, after the program");
            stage.Eye.Camera.Show([.. Picture.SkipLast(2), 0x01, 0xFF, 0xD9]);
            var asked = stage.Eye.Camera.PicturesAsked;
            await UntilAsync(() => stage.Eye.Camera.PicturesAsked >= asked + 2, "Two newer photos");

            Assert.That(stage.Woken.Type("yes"), Is.Empty, "the program opens it, with no model asked");
            await UntilAsync(() => stage.Photos.Viewer.Given.Count == 1, "The photo");
            var whileThere = stage.Photos.Viewer.Given.Single().Jpeg;
            stage.Woken.TypeWhileAway("show me");
            await UntilAsync(() => stage.Photos.Viewer.Given.Count == 2, "The photo while the Eye is away");

            Assert.That(whileThere, Is.EqualTo(Picture));
            Assert.That(stage.Photos.Viewer.Given.Last().Jpeg, Is.EqualTo(Picture));
            Assert.That(stage.Woken.Lines.Count(line => line.Contains("post ")), Is.EqualTo(1),
                "nothing newer was told");
        });
    }

    /// <summary>
    /// The first word offers its photo while the full reading still runs. Asked for then, it opens at once as it was
    /// taken, and its copy with the marks follows with one line of its own.
    /// </summary>
    [Test]
    public Task AQuickYes_OpensThePhoto_AndItsMarksFollow()
    {
        var held = new TaskCompletionSource();
        var looks = new Looks { SaysSomethingNewOnce = true, Box = "100,100,300,600", Held = (1, held.Task) };
        return WatchAsync(looks, async stage =>
        {
            await UntilAsync(() => stage.Woken.Lines.Count == 1 && looks.IsHolding, "The first word");
            stage.Woken.TypeWhileAway("show me");
            await UntilAsync(
                () => stage.Woken.Lines.Any(line => line.StartsWith("Here it is, from ", StringComparison.Ordinal)),
                "The photo as it is");
            var atOnce = stage.Photos.Viewer.Given.Single().Path;

            held.SetResult();
            await UntilAsync(() => stage.Woken.Lines.Contains(WithMarks), "The marks");
            await UntilAsync(() => stage.Woken.Lines.Any(line => line.Contains("post 1")), "What the look says");

            Assert.Multiple(() =>
            {
                Assert.That(atOnce, Does.Not.EndWith("-marked.jpg"));
                Assert.That(stage.Photos.Viewer.Given, Has.Count.EqualTo(2));
                Assert.That(stage.Photos.Viewer.Given.Last().Path, Does.EndWith("-marked.jpg"));
                Assert.That(stage.Woken.Lines.Count(line => line == WithMarks), Is.EqualTo(1));
            });
        }, """{"count":1,"who":"man","where":"left","sure":true}""");
    }

    /// <summary>The line that comes with the marks.</summary>
    private const string WithMarks = "Here it is with the marks.";

    /// <summary>A real picture, since a first word is said of a smaller copy.</summary>
    private static readonly byte[] Night = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    /// <summary>Quiet ends the look that runs, and no other follows.</summary>
    [Test]
    public Task Quiet_EndsTheLookThatRuns_AndNoOtherFollows()
    {
        var looks = new Looks { Held = (2, new TaskCompletionSource().Task) };
        return WatchAsync(looks, async stage =>
        {
            await UntilAsync(() => looks.IsHolding, "The second look");

            stage.Woken.Type("quiet");
            var since = Stopwatch.StartNew();
            await UntilAsync(() => looks.WasBrokenOff, "The end of the look that ran");
            // Long before the turn's own time would have ended it.
            Assert.That(since.Elapsed, Is.LessThan(TimeSpan.FromSeconds(3)));
            var (asked, lines) = (stage.Eye.Camera.PicturesAsked, stage.Woken.Lines.Count);
            await PassAsksAsync(stage.Eye, 3);

            Assert.That(stage.Eye.Camera.PicturesAsked, Is.EqualTo(asked));
            Assert.That(stage.Woken.Lines, Has.Count.EqualTo(lines));
        });
    }

    /// <summary>
    /// A chat beside an Eye before which somebody stays, on the settings the program comes with. With a first sight its
    /// camera takes a real picture.
    /// </summary>
    private static async Task WatchAsync(Looks looks, Func<Stage, Task> check, string? firstSight = null,
        string? stillLookingEvery = null)
    {
        await using var eye = await StartInAnAlertAsync(picture: firstSight is null ? null : Night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small, Standing = looks.Answer };
        if (firstSight is not null) model.FirstSight = firstSight;
        var settings = Switches();
        settings.Remove("Awake:NextLookAfter");
        settings.Remove(WordsWithin);
        if (stillLookingEvery is not null) settings["Awake:StillLookingEvery"] = stillLookingEvery;

        await BenchChat.RunAsync(model, settings, photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            eye.Presence.Sense(Reading(someone: false));
            await PassAsksAsync(eye, 2);
            eye.Presence.Sense(Reading(someone: true));

            await check(new Stage(eye, photos, model, chat, woken));
        });
    }

    /// <summary>All a test goes by while somebody stays.</summary>
    private sealed record Stage(PretendEye Eye, PretendPhotos Photos, ScriptedModel Model, BenchChat Chat,
        WokenChat Woken);

    /// <summary>
    /// Answers any number of looks, each the same way: the reader sees one man, and the woken AI says where he is.
    /// </summary>
    private sealed class Looks
    {
        /// <summary>What he does in one look after the other, so each has something new.</summary>
        private static readonly string[] Doings =
            ["types", "opens a drawer", "reads a book", "drinks coffee", "folds a shirt", "waves", "sweeps", "phones"];

        /// <summary>Where the reader says he is; empty when it gives no place.</summary>
        public string Box { get; init; } = "";

        private int _reads;
        private int _ends;
        private volatile bool _isHolding;
        private volatile bool _wasBrokenOff;

        /// <summary>Which look the reader doesn't answer until then, counted from 1; none by default.</summary>
        public (int Look, Task Until)? Held { get; init; }

        /// <summary>When the woken AI finds its words; at once by default.</summary>
        public Task WordsAfter { get; init; } = Task.CompletedTask;

        /// <summary>Whether he goes on with the same, so only its first look finds something new.</summary>
        public bool SaysSomethingNewOnce { get; init; }

        /// <summary>Whether the held look waits.</summary>
        public bool IsHolding => _isHolding;

        /// <summary>Whether the held look was broken off.</summary>
        public bool WasBrokenOff => _wasBrokenOff;

        /// <summary>A reader's request and the woken AI's are its own; the chat's aren't.</summary>
        public Task<AIContent>? Answer(IReadOnlyList<ChatMessage> sent, ChatOptions? options, CancellationToken stop)
        {
            var tools = options?.Tools ?? [];
            if (tools.Count == 0) return ReadAsync(stop);
            return tools.All(tool => tool.Name != "Conclude") ? null : FinishAsync(stop);
        }

        /// <summary>How the AI ends its next turn.</summary>
        private async Task<AIContent> FinishAsync(CancellationToken stop)
        {
            await WordsAfter.WaitAsync(stop);
            return End("SomethingNew", $"Man 1 is at post {Interlocked.Increment(ref _ends)}.");
        }

        /// <summary>The reader's answer, held back for the look the test holds.</summary>
        private async Task<AIContent> ReadAsync(CancellationToken stop)
        {
            var read = Interlocked.Increment(ref _reads);
            if (Held is var (look, until) && read == look)
            {
                _isHolding = true;
                try
                {
                    await until.WaitAsync(stop);
                }
                catch (OperationCanceledException)
                {
                    _wasBrokenOff = true;
                    throw;
                }
                finally
                {
                    _isHolding = false;
                }
            }

            var does = SaysSomethingNewOnce ? Doings[0] : Doings[(read - 1) % Doings.Length];
            // Only from the second look on is there a list with him on it.
            return new TextContent(OneMan(does, Box, like: read > 1 ? 1 : null));
        }
    }
}
