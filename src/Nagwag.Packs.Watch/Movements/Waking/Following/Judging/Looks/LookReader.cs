using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Short;
using Nagwag.Packs.Watch.Movements.Waking.Timing;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// Has a model read a photo the person finder looked at. One short question decides with the finder who is there, and
/// the full description beside it only adds to that.
/// </summary>
/// <param name="reader">What reads the photo.</param>
/// <param name="thinking">How hard it may think.</param>
/// <param name="judge">What weighs the short answer against the finder.</param>
internal sealed class LookReader(PictureReader reader, LeastThinking thinking, PhotoJudge judge)
{
    /// <summary>
    /// Whether the full description of a photo that is clearly empty may be let go as soon as the finder has somebody
    /// in a newer one.
    /// </summary>
    public bool MayLetGo { get; init; }

    /// <summary>
    /// The description as far as the verdict bears it out. It fails as a reading does when neither answer came to
    /// anything, or when the model's credit is used up.
    /// </summary>
    /// <param name="finds">What the finder found on the photo.</param>
    /// <param name="question">The question for the full description, whose photo passed already.</param>
    /// <param name="hear">Hears at once what the model found, whether it sees anybody and how many.</param>
    /// <param name="raised">Hears a verdict that a late find raised, or that a failed reading leaves.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    /// <param name="stop">What ends it.</param>
    public async Task<JudgedReading> ReadAsync(PhotoFinds finds, StoryQuestion question,
        Action<string, HelperSight, int?> hear, Action<WatchVerdict> raised, Action thinksNow, CancellationToken stop)
    {
        var picture = question.Pictures[^1].Picture;
        using var describing = CancellationTokenSource.CreateLinkedTokenSource(stop);
        // Side by side, so the short one costs no time and the photo after this one waits no longer.
        var counting = TryAsync(thinking.ReadAsync(hard =>
            reader.ReadCountAsync(picture, finds.CloseUps, question.IsSmaller, hard, stop), thinksNow));
        var telling = TryAsync(thinking.ReadAsync(hard =>
            reader.ReadStoryAsync(question with { Effort = hard }, StoryLimits.Default, describing.Token), thinksNow));

        var (count, _) = await counting;
        // One that was left behind may come after the next look, or in another visit.
        stop.ThrowIfCancellationRequested();
        if (count is not null) judge.NoteStep(finds.Photo, LookStep.Count);
        var judged = count is null ? null : judge.Judge(finds, ModelOpinion.Of(count), raised, stop);
        hear(FindingWords.Tell(count, judged?.Verdict.Verdict), FindingWords.SightOf(count), count?.Count);

        if (MayLetGo && judged is not null && judge.IsClearlyEmpty(finds.Photo, judged.Verdict) &&
            await WaitForSomebodyAsync(telling, finds.Photo, stop) is { } sooner)
        {
            // Whoever came is in the newer photo, with all else that still stands there. Of this one it stays known
            // that nobody was in it.
            await describing.CancelAsync();
            var nobody = JudgedReading.StandIn(count!) with { MayBeMore = false };
            return JudgedReading.Of(nobody, judged, finds.Visit.Maybes.HasOpen) with { Sooner = sooner };
        }

        var (story, failure) = await telling;
        stop.ThrowIfCancellationRequested();
        if (story is not null) judge.NoteStep(finds.Photo, LookStep.Story);
        story = story is null ? null : judge.HoldToItsList(story, finds.Photo);
        // Without the short answer the description has to say who is there, held against the finder all the same.
        judged ??= judge.Judge(finds, story is null ? ModelOpinion.NoAnswer : ModelOpinion.Of(story), raised, stop);
        if (failure is not null && (count is null || failure.Why is ReadingFailure.NoCredit))
        {
            // What the finder saw still counts, since a look that failed never says that nobody is there.
            raised(judged.Verdict);
            throw failure;
        }

        story = story is null ? null : CopiedPeople.LeaveOut(story, judged.Look, count);
        // A finder that was too late for the question may have its answer by now.
        var found = finds.Newest ?? judge.FindDone(finds.Photo);
        if (story is not null)
        {
            var described = story.Others.Count(other => other.Kind is OtherKind.Vehicle);
            story = UnknownThings.Settle(story, question.Others, found);
            story = new FoundVehicles(question.Others).BearOut(story, found);
            story = judge.Vehicles.MarkNew(story, described, finds.Photo, found);
        }

        var isPerson = story is not null && judged.Verdict.Verdict is PersonVerdict.Person;
        // Before it is asked who may be there, since whoever only the description counts is one of them.
        if (isPerson) finds.Visit.NoteMore(finds, judged.Look, JudgedReading.CountMost(story!, judged));
        var read = JudgedReading.Of(ShortWords.AddTo(story ?? JudgedReading.StandIn(count!), count), judged,
            finds.Visit.Maybes.HasOpen);
        if (isPerson && FindingWords.TellMore(story!, count) is { } more)
            hear(more, HelperSight.Somebody, story!.MostPeople);
        if (reader.GivesPlaces) return read;

        var marks = JudgedMarks.Of(judged.Look, found).MarkStory(read.Reading);
        return read with { Reading = read.Reading with { Marks = marks } };
    }

    /// <summary>A description that no finder looked beside, without the things whose kind nobody could name.</summary>
    public static StoryReading Settle(StoryReading story, IReadOnlyList<ListedOther> listed) =>
        UnknownThings.Settle(story, listed, finds: null);

    /// <summary>The newer photo with somebody in it, unless this description is there first.</summary>
    private async Task<EyePhoto?> WaitForSomebodyAsync(Task telling, EyePhoto photo, CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var coming = judge.WaitForSomebodyAsync(photo, over.Token);
        await Task.WhenAny(telling, coming);
        var sooner = !telling.IsCompleted && coming.IsCompletedSuccessfully ? await coming : null;
        await over.CancelAsync();
        return sooner;
    }

    /// <summary>What was read, or why nothing was, so one answer that fails takes nothing from the other.</summary>
    private static async Task<(T? Read, ReadingFailedException? Failure)> TryAsync<T>(Task<T> reading)
        where T : class
    {
        try
        {
            return (await reading, null);
        }
        catch (ReadingFailedException failure)
        {
            return (null, failure);
        }
    }
}
