using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.Finding;
using Nagwag.Packs.Watch.Messages.Finding.Holes;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing.Checking;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// Checks a photo that somebody asked for as the watch checks its own: the person finder first, one short question
/// beside the description, and the same verdict. Each photo stands by itself and changes nothing of the visit.
/// </summary>
/// <param name="finder">What finds people first.</param>
/// <param name="reader">What reads the photo.</param>
/// <param name="findLog">Where each verdict is written down.</param>
/// <param name="clock">The time.</param>
internal sealed class AskedPhotoCheck(FittedSpotter finder, PictureReader reader, Func<ILogger> findLog,
    TimeProvider clock) : IPeopleCheck
{
    /// <summary>The longest the finder is waited for. Somebody who asked waits for the model far longer.</summary>
    private static readonly TimeSpan LongestFind = TimeSpan.FromSeconds(3);

    /// <summary>Hears what the finder found on the photo, also when its description fails.</summary>
    public Action<WatchPhotoRead>? NoteFound { get; init; }

    private readonly LeastThinking _thinking = reader.Thinking ?? new LeastThinking(ReasoningEffort.None);

    /// <inheritdoc />
    public async Task<CheckedLook> ReadAsync(EyePhoto photo, PictureToRead picture, Func<Task<LookReading>> describe,
        CancellationToken stop)
    {
        // A judge of its own, so nobody of the visit makes somebody in this photo sure, or the other way round.
        var book = new StillBook(finder.Spotter, new LocalTracker(finder.Limits.Tracks, clock));
        var judge = new PhotoJudge(book, finder.Limits with { LookWaits = LongestFind }, new AwakeLog(findLog()),
            clock);
        var finds = await judge.FindAsync(photo, stop);

        var counting = TryCountAsync(picture, finds, stop);
        LookReading look;
        try
        {
            look = await describe();
        }
        finally
        {
            // It never throws but for the caller's own stop, and isn't left running alone.
            await ((Task)counting).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (judge.ListFound(photo) is { } found)
                NoteFound?.Invoke(new WatchPhotoRead(photo, WatchPhotoStage.Look, null, null) { Found = found });
        }

        var count = await counting;
        var judged = judge.Judge(finds, count is null ? JudgedLook.OpinionOf(look) : ModelOpinion.Of(count),
            _ => { }, stop);
        var cut = JudgedLook.Cut(look, judged);
        if (!reader.GivesPlaces)
        {
            var marks = JudgedMarks.Of(judged.Look, finds.Newest ?? judge.FindDone(photo));
            cut = cut with { Marks = marks.MarkLook(cut, look.Persons.Count) };
        }

        return new CheckedLook(cut, Tell(finds.Newest, count, judged, look));
    }

    private async Task<CountReading?> TryCountAsync(PictureToRead picture, PhotoFinds finds, CancellationToken stop)
    {
        try
        {
            return await _thinking.ReadAsync(
                hard => reader.ReadCountAsync(picture, finds.CloseUps, isSmaller: false, hard, stop), () => { });
        }
        catch (ReadingFailedException)
        {
            // The description says who is there then, and is held against the finder all the same.
            return null;
        }
    }

    /// <summary>What each said, in our own words alone, and what that leaves in doubt.</summary>
    private static string Tell(StillFinds? finds, CountReading? count, Judgement judged, LookReading look)
    {
        var sure = judged.Look.Sure;
        var most = Math.Max(look.Persons.Count, Math.Max(judged.Look.Counted, judged.Look.Found.Count));
        var said = new WhoSaidWhatHoles(FindingWords.Tell(finds),
            count is null ? MessageText.Format(FindingMessage.NoAnswer) : CountWords.Tell(count.Count));
        var more = new MoreUnsureHoles(CountWords.Tell(sure), most);
        var words = MessageText.Format(FindingMessage.WhoSaidWhat, said);
        return judged.Verdict.Verdict switch
        {
            PersonVerdict.Person when most > sure => $"{words} {MessageText.Format(FindingMessage.MoreUnsure, more)}",
            PersonVerdict.Person or PersonVerdict.Nobody => words,
            _ => $"{words} {MessageText.Format(FindingMessage.NobodySure)}"
        };
    }
}
