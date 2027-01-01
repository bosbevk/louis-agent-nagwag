using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Actions;

/// <summary>The watch can use its previous photos for action while the current photo gives its own reading.</summary>
public sealed class VisitActionTests
{
    private const string Action = "raises the orange handle";
    private const string Answer = """{"steps":[],"now":"raises the orange handle (A)","seen":"clear"}""";

    /// <summary>The six earlier captures go into one JPEG, and the current capture follows in full.</summary>
    [Test]
    public async Task OptIn_SendsPreviousFramesAndTheCurrentOneWhole()
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true });
        var current = visit.Camera.Still;
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        Assert.That(visit.Reader.Asks.Count, Is.EqualTo(3), "two single-photo reads followed by one action read");
        var ask = visit.Reader.Asks[2];
        var photos = ask.Messages.SelectMany(message => message.Contents).OfType<DataContent>().ToArray();
        var lines = ask.Messages.SelectMany(message => message.Contents).OfType<TextContent>()
            .SelectMany(text => text.Text.Split('\n')).Where(line => line.StartsWith("Photo ")).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(lines.Select(line => line.Split(',')[0]), Is.EqualTo(
                new[] { "Photo 4", "Photo 5", "Photo 6", "Photo 7", "Photo 8", "Photo 9" }));
            var selected = visit.Story.Photos.ListLast(7).Take(6).ToArray();
            Assert.That(lines.Zip(selected).All(one => one.First.Contains($"{one.Second.At.UtcDateTime:HH:mm:ss.fff}")),
                Is.True, "the labels use the capture times, with no invented intervals");
            Assert.That(lines, Has.All.EndsWith("the whole photo"));
            Assert.That(PictureSize.TryRead(photos[0].Data.Span), Is.EqualTo(new PictureSize(1344, 960)));
            Assert.That(photos[1].Data.ToArray(), Is.EqualTo(current));
            Assert.That(ask.Options?.Tools, Is.Null.Or.Empty);
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Contain(Action));
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Not.Contain("(A)"));
            Assert.That(visit.Rig.People.List(), Has.Count.EqualTo(2));
            Assert.That(visit.Rig.TurnsCounted, Is.EqualTo(2), "the action is counted with its turn");
        });
    }

    /// <summary>Local midnight does not reorder the action frames or hide their offset and milliseconds.</summary>
    [Test]
    public async Task ActionFrameTimes_FollowTheChatZoneAcrossMidnight()
    {
        var limits = WakeLimits.Default with { ReadVisitActions = true };
        await using var visit = await VisitAsync(limits, setClock: clock =>
        {
            var zone = TimeZoneInfo.CreateCustomTimeZone("Johannesburg", TimeSpan.FromHours(2), null, null);
            clock.SetLocalTimeZone(zone);
            clock.SetUtcNow(new DateTimeOffset(2027, 1, 10, 21, 59, 44, 500, TimeSpan.Zero));
        });
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        var lines = visit.Reader.Asks.Last().Messages.SelectMany(message => message.Contents).OfType<TextContent>()
            .SelectMany(text => text.Text.Split('\n')).Where(line => line.StartsWith("Photo ")).ToArray();
        Assert.That(lines, Is.EqualTo(new[]
        {
            "Photo 4, 10 January 23:59:56.500 +02:00, the whole photo",
            "Photo 5, 10 January 23:59:59.500 +02:00, the whole photo",
            "Photo 6, 00:00:02.500 +02:00, the whole photo",
            "Photo 7, 00:00:05.500 +02:00, the whole photo",
            "Photo 8, 00:00:08.500 +02:00, the whole photo",
            "Photo 9, 00:00:11.500 +02:00, the whole photo"
        }));
    }

    /// <summary>The export follows the actual action request, including unread stills the collage used.</summary>
    [TestCase(true, Answer, null)]
    [TestCase(true, "not the form", ReadingFailure.NotTheForm)]
    [TestCase(false, Answer, null)]
    public async Task ExportPairsTheActualCollageAndIncludedStills(bool enabled, string answer, ReadingFailure? failure)
    {
        var exported = new List<WatchPhotoRead>();
        var limits = WakeLimits.Default with { ReadVisitActions = enabled };
        await using var visit = await VisitAsync(limits, record: exported.Add, unreadable: 6);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(answer));
        await visit.LookAsync();

        var actions = exported.Where(read => read.Stage is WatchPhotoStage.Action).ToArray();
        Assert.That(actions, Has.Length.EqualTo(enabled ? 1 : 0));
        if (!enabled) return;

        var action = actions.Single();
        var evidence = action.Action!;
        var images = visit.Reader.Asks.Last().Messages.SelectMany(message => message.Contents)
            .OfType<DataContent>().ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(evidence.Prior.Select(frame => frame.TileNumber), Is.EqualTo(new long[] { 4, 5, 7, 8, 9 }));
            Assert.That(evidence.Prior.Any(frame => exported.Any(read => ReferenceEquals(read.Photo, frame.Photo))),
                Is.False, "the prior frames were never read alone");
            Assert.That(evidence.Collage!.Value.ToArray(), Is.EqualTo(images[0].Data.ToArray()));
            Assert.That(action.Photo.Jpeg.ToArray(), Is.EqualTo(images[1].Data.ToArray()));
            Assert.That(evidence.Failure, Is.EqualTo(failure));
            Assert.That(action.Explanation, Is.EqualTo(failure is null ? Action : null));
        });
    }

    /// <summary>
    /// Photos that are too much for one question never go out, so none of them is kept as one the Looking agent got.
    /// Those of an ordinary question are.
    /// </summary>
    [TestCase(0, 7)]
    [TestCase(4 * 1024 * 1024, 1)]
    public async Task PhotosOfAQuestionThatIsTooBig_AreNotKept(int more, int kept)
    {
        await using var visit = await VisitAsync(
            WakeLimits.Default with { ReadVisitActions = true, PacketPhotos = 7 });
        var at = visit.Rig.Clock.GetUtcNow();
        for (var second = 1; second <= 6; second++)
        {
            // What stands after a JPEG's end makes it larger and changes nothing in it.
            var photo = new EyePhoto((byte[])[.. visit.Camera.Still, .. new byte[more]], "Earlier capture")
            {
                TakenAt = at.AddSeconds(second)
            };
            visit.Story.Photos.Add(photo, at.AddSeconds(second));
        }

        var keeper = new CountedKeeper();
        visit.Rig.Passed.Keeper = keeper;
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(10));
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        Assert.That((keeper.Kept, visit.Reader.Asks.Count), Is.EqualTo((kept, more == 0 ? 3 : 2)));
    }

    /// <summary>An action can justify narration without adding anybody to the count of the current photo.</summary>
    [Test]
    public async Task ClearAction_CanWakeTheNarratorWithoutNewSinglePhotoNews()
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true });
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan(like: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That(visit.Rig.Calls, Has.Count.EqualTo(2));
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Contain(Action));
            Assert.That(visit.Rig.People.List(), Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// A packet's photos go to the reader, and the AI that is woken hears its words with no picture, link or file
    /// name. The same search finds each picture in what the reader got.
    /// </summary>
    [Test]
    public async Task APacketsPhotos_NeverReachTheNarrator()
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true });
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        // Every JPEG begins with these letters as base64, the collage of a packet too.
        string[] signs = ["/9j/", "data:image", "nagwag://", ".jpg"];
        var pictures = visit.Reader.Asks[^1].Messages.SelectMany(message => message.Contents).OfType<DataContent>();
        var heard = string.Join('\n', visit.Rig.Calls.Select(call => $"{call} {call.Looked}"));
        Assert.Multiple(() =>
        {
            Assert.That(heard, Does.Contain(Action), "the packet's words are among what is searched");
            Assert.That(signs.Where(heard.Contains), Is.Empty);
            Assert.That(pictures.Select(picture => signs.Count(picture.Uri.Contains)), Is.EqualTo(new[] { 2, 2 }));
        });
    }

    /// <summary>The ordinary reading is kept if the action read is disabled.</summary>
    [Test]
    public async Task Disabled_UsesOnlyTheOrdinaryReads()
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = false });
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That(visit.Reader.Asks, Has.Count.EqualTo(2));
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Not.Contain(Action));
        });
    }

    /// <summary>
    /// The record gets each step and the Looking agent's whole answer, while the Manager still hears one thing alone.
    /// </summary>
    [Test]
    public async Task TheRecord_GetsAllOfTheAnswers()
    {
        const string both = """
            {"steps":[{"who":"only","kind":"puts_down","from":4,"to":5,"what":"a crate (A)"}],
             "now":"raises the orange handle","seen":"clear"}
            """;
        var exported = new List<WatchPhotoRead>();
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true },
            record: exported.Add);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(both));
        await visit.LookAsync();

        var story = exported.Last(read => read.Stage is WatchPhotoStage.Story);
        Assert.Multiple(() =>
        {
            Assert.That(exported.Single(read => read.Action is not null).Action!.Answer!.Steps.Single().What,
                Does.StartWith("a crate").And.Not.Contain("(A)"));
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Contain(Action).And.Not.Contain("crate"));
            Assert.That((story.Story!.Persons.Count, story.Names.Count), Is.EqualTo((2, 2)));
        });
    }

    /// <summary>A request that an eval's own spending limit stopped sent no collage, so none is exported.</summary>
    [Test]
    public async Task ARequestThatNeverLeft_ExportsNoActionEvidence()
    {
        var exported = new List<WatchPhotoRead>();
        var limits = WakeLimits.Default with { ReadVisitActions = true };
        await using var visit = await VisitAsync(limits, record: exported.Add);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)),
            () => Task.FromException<string>(new ReadingFailedException(ReadingFailure.BudgetReached)));
        await visit.LookAsync();

        Assert.That(exported.Select(read => read.Stage), Does.Not.Contain(WatchPhotoStage.Action));
    }

    /// <summary>The ordinary look still works with too few actual capture times, or with an untried model.</summary>
    [TestCase(1, PictureSight.Yes)]
    [TestCase(8, PictureSight.Untried)]
    public async Task NotEnoughTimedFramesOrUnsupportedModel_UsesOnlyTheOrdinaryReads(int timed, PictureSight sight)
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true },
            timed: timed, sight: sight);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(Answer));
        await visit.LookAsync();

        Assert.That(visit.Reader.Asks, Has.Count.EqualTo(2));
    }

    /// <summary>A failed or inconclusive action leaves the ordinary reading and narrator in place.</summary>
    [TestCase("not the form")]
    [TestCase("""{"steps":[],"now":"unclear","seen":"cannot_tell"}""")]
    public async Task AReadingThatCannotBeUsed_LeavesTheOrdinaryReadingInPlace(string answer)
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true });
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => Task.FromResult(answer));
        await visit.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That(visit.Reader.Asks, Has.Count.EqualTo(3));
            Assert.That(visit.Rig.Calls.Last().Looked, Does.Not.Contain("Another reading suggests"));
            Assert.That(visit.Rig.People.List(), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// An action reader that times out cannot prevent ordinary narration, however hard a person has it think.
    /// </summary>
    [TestCase(null)]
    [TestCase(ReasoningEffort.High)]
    public async Task ASlowActionRead_IsStoppedAndOrdinaryNarrationFollows(ReasoningEffort? effort)
    {
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true }, wordsWithin: 1,
            effort: effort);
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => reply.Task);
        visit.Rig.MoveAfterSeconds(3);
        try
        {
            await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 3, "The waiting action request");
            visit.Rig.Clock.Advance(TimeSpan.FromSeconds(1));
            await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 2, "Ordinary narration after the deadline");
            Assert.Multiple(() =>
            {
                Assert.That(visit.Reader.Asks, Has.Count.EqualTo(3));
                Assert.That(visit.Reader.Asks[2].Stop.IsCancellationRequested, Is.True);
                Assert.That(visit.Rig.Calls.Last().Looked, Does.Not.Contain("Another reading suggests"));
            });
        }
        finally
        {
            reply.TrySetResult(Answer);
        }
    }

    /// <summary>A model that thinks has longer for an action, but never longer than the words may wait.</summary>
    [TestCase(0, null, 15)]
    [TestCase(0, ReasoningEffort.High, 20)]
    [TestCase(1, ReasoningEffort.High, 1)]
    public async Task Thinking_GetsMoreTimeWithinTheWords(int wordsWithin, ReasoningEffort? effort, int seconds)
    {
        await using var visit = new FollowRig(effort: effort);
        var limits = WakeLimits.Default with { WordsWithin = TimeSpan.FromSeconds(wordsWithin) };
        var action = new VisitAction(visit.Rig.Parts, limits, DoingLimits.Watch, visit.Rig.Clock);

        Assert.That(action.LongestReadBy(visit.Story), Is.EqualTo(TimeSpan.FromSeconds(seconds)));
    }

    /// <summary>Quiet cancels the action request and the narrator cannot announce a late reply.</summary>
    [Test]
    public async Task QuietDuringAction_StopsTheRequestBeforeNarration()
    {
        var exported = new List<WatchPhotoRead>();
        await using var visit = await VisitAsync(WakeLimits.Default with { ReadVisitActions = true },
            record: exported.Add);
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.TwoPeople(man: 1)), () => reply.Task);
        visit.Rig.MoveAfterSeconds(3);
        try
        {
            await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 3, "The action request");
            visit.Rig.Watch.SetQuiet(true);
            await visit.Rig.UntilAsync(() => visit.Reader.Asks[2].Stop.IsCancellationRequested, "The request's stop");
        }
        finally
        {
            reply.TrySetResult(Answer);
        }

        await visit.Rig.UntilAsync(() => visit.Rig.Log.Lines.Any(line =>
            line.Text.Contains("quiet was asked for meanwhile", StringComparison.Ordinal)), "The quiet turn ended");
        Assert.Multiple(() =>
        {
            Assert.That(visit.Rig.Calls, Has.Count.EqualTo(1));
            Assert.That(exported.Select(read => read.Stage), Does.Not.Contain(WatchPhotoStage.Action));
        });
    }

    /// <summary>Starts a visit, then keeps eight earlier frames at their actual three-second capture times.</summary>
    private static async Task<FollowRig> VisitAsync(WakeLimits limits, int timed = 8,
        PictureSight sight = PictureSight.Yes, int wordsWithin = 0, Action<WatchPhotoRead>? record = null,
        int unreadable = 0, Action<DeadlineClock>? setClock = null, ReasoningEffort? effort = null)
    {
        var visit = new FollowRig(most: limits, realPhoto: true, sight: sight, wordsWithin: wordsWithin,
            useReaderClock: true, recordTestRead: record, effort: effort);
        try
        {
            setClock?.Invoke(visit.Rig.Clock);
            visit.Show(FollowRig.AMan());
            await visit.LookAsync();
            visit.Camera.Strip = StripReply.WithoutStrip(StripOutcome.NotPutOn);
            var now = visit.Rig.Clock.GetUtcNow();
            for (var i = 1; i <= 8; i++)
            {
                var at = now.AddSeconds(i * 3);
                var jpeg = i + 1 == unreadable ? new byte[] { 1, 2, 3 } : visit.Camera.Still;
                var photo = new EyePhoto(jpeg, "Earlier capture") { TakenAt = i <= timed ? at : null };
                visit.Story.Photos.Add(photo, at);
            }
            visit.Camera.Still = File.ReadAllBytes(RepositoryFolder.PathOf(
                "src/Nagwag.Devices.Emulators/Camera/Pictures/night-002.jpg"));
            visit.Rig.Clock.Advance(TimeSpan.FromSeconds(30));
            return visit;
        }
        catch
        {
            await visit.DisposeAsync();
            throw;
        }
    }

    /// <summary>Counts the photos it is given to keep.</summary>
    private sealed class CountedKeeper : IPhotoKeeper
    {
        private int _kept;

        /// <summary>How many it was given.</summary>
        public int Kept => Volatile.Read(ref _kept);

        /// <inheritdoc />
        public Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo)
        {
            Interlocked.Increment(ref _kept);
            return Task.FromResult<LossCause?>(null);
        }

        /// <inheritdoc />
        public void NoteRead(WatchPhotoRead read)
        {
        }

        /// <inheritdoc />
        public void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
        {
        }

        /// <inheritdoc />
        public void KeepScene(PhotoScene scene)
        {
        }
    }
}
