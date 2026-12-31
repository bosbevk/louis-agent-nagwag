using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.Doing;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Pictures.Collages;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Actions;

/// <summary>Reads an optional action observation from the captures already kept for this visit.</summary>
internal sealed class VisitAction(AwakeParts parts, WakeLimits limits, DoingLimits room, TimeProvider clock)
{
    private const int MostEarlier = 6;
    private const int LeastEarlier = 2;

    private volatile bool _unsupported;

    /// <summary>What somebody was doing, or none when an optional reading cannot be made or used.</summary>
    public async Task<DoingReading?> ReadAsync(StoryLook story, EyePhoto current, CancellationToken stop)
    {
        if (!CanRead(story)) return null;

        stop.ThrowIfCancellationRequested();
        var earlier = story.Photos.ListBefore(current, MostEarlier);
        if (MakeQuestion(earlier, current, clock) is not { } question) return null;

        try
        {
            return await ReadQuestionAsync(story, earlier, current, question, stop);
        }
        catch (ReadingFailedException)
        {
            // An ordinary look goes ahead without it.
            return null;
        }
    }

    /// <summary>Whether a still's action may be read by this host and its configured reader.</summary>
    public bool CanRead(StoryLook story) =>
        limits.ReadVisitActions && !_unsupported && parts.CanLook && story.CanReadActions;

    /// <summary>The longest one read by this reader may take.</summary>
    public TimeSpan LongestReadBy(StoryLook story) => AnswerRoomOf(story).LongestAnswer;

    /// <summary>What a model is asked about a packet; none when its stills can't make a question.</summary>
    public DoingQuestion? MakeQuestion(VisitPacket packet) =>
        MakeQuestion([.. packet.Earlier.OfType<VisitPhoto>()], packet.Current.Photo, clock);

    /// <summary>
    /// Reads a packet's question. None when the model can't tell; a read that fails goes on as a failure, so whoever
    /// asked for it knows.
    /// </summary>
    public Task<DoingReading?> ReadPacketAsync(StoryLook story, VisitPacket packet, DoingQuestion question,
        CancellationToken stop) =>
        ReadQuestionAsync(story, [.. packet.Earlier.OfType<VisitPhoto>()], packet.Current.Photo, question, stop);

    /// <summary>
    /// The room for an answer, thinking counted in, which is never longer than the person's words may wait.
    /// </summary>
    private DoingLimits AnswerRoomOf(StoryLook story)
    {
        var thinking = story.WithTimeToThink(room);
        return limits.WordsWithin > TimeSpan.Zero && limits.WordsWithin < thinking.LongestAnswer
            ? thinking with { LongestAnswer = limits.WordsWithin }
            : thinking;
    }

    /// <summary>Reads a prepared question and pairs the answer with the exact frames sent.</summary>
    private async Task<DoingReading?> ReadQuestionAsync(StoryLook story, IReadOnlyList<VisitPhoto> earlier,
        EyePhoto current, DoingQuestion question, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        try
        {
            var observation = OneObservation(await story.ReadActionAsync(question, AnswerRoomOf(story), stop));
            Record(story.RecordTestRead, current, question, earlier, observation, null, stop);
            return observation;
        }
        catch (ReadingFailedException failure)
        {
            // A provider that rejected this request shape is not asked the same way next time, by anybody here.
            if (failure.Why is ReadingFailure.BadRequest) _unsupported = true;
            if (failure.Why is not (ReadingFailure.TooBig or ReadingFailure.BudgetReached))
                Record(story.RecordTestRead, current, question, earlier, null, failure.Why, stop);
            throw;
        }
    }

    /// <summary>Pairs the exact collage and included prior captures with this request's outcome.</summary>
    private static void Record(Action<WatchPhotoRead>? record, EyePhoto current, DoingQuestion question,
        IReadOnlyList<VisitPhoto> earlier, DoingReading? observation, ReadingFailure? failure, CancellationToken stop)
    {
        if (record is null || stop.IsCancellationRequested) return;

        var prior = question.Photos.Join(earlier, tile => tile.Number, photo => photo.Number,
            (tile, photo) => new WatchActionFrame(photo.Photo, tile.Number)).ToArray();
        var words = observation is null ? null : LookWords.TellAction(observation);
        record(new WatchPhotoRead(current, WatchPhotoStage.Action, null, words)
        {
            Action = new WatchActionRead(question.Small[0].Jpeg, prior, failure)
        });
    }

    /// <summary>One usable observation, with any made-up photo pointers removed before the narrator sees it.</summary>
    private static DoingReading? OneObservation(DoingReading answer)
    {
        if (answer.Seen is not DoingSeen.Clear) return null;

        var now = WithoutPointers(answer.Now);
        if (now.Length > 0) return answer with { Now = now, Steps = [] };

        return answer.Steps.FirstOrDefault() is { } step
            ? answer with { Now = "", Steps = [step with { What = WithoutPointers(step.What) }] }
            : null;
    }

    /// <summary>Removes invented labels since none was sent with these frames.</summary>
    private static string WithoutPointers(string words) => LabelsSaid.TakeOutHalf(LabelsSaid.TakeOut(words, [])).Trim();

    /// <summary>The retained frames that could be drawn, followed by the current look's original JPEG.</summary>
    private static DoingQuestion? MakeQuestion(IReadOnlyList<VisitPhoto> earlier, EyePhoto current, TimeProvider clock)
    {
        if (earlier.Count < LeastEarlier || PictureSize.TryRead(current.Jpeg.Span) is null) return null;

        var zone = clock.LocalTimeZone;
        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
        var photos = earlier.Select(one => ToCollagePhoto(one, now, zone)).ToArray();
        var words = new CollageWords(MessageText.Format(DoingMessage.CollageWhole),
            MessageText.Format(DoingMessage.CollageEmpty));
        try
        {
            var collage = CollageMaker.Make(photos, words);
            IReadOnlyList<DoingPhoto> sent = [.. photos.Where(photo => !collage.LeftOut.Contains(photo.Number))
                .Select(photo => new DoingPhoto(photo.Number, photo.Time, collage.Whole.Contains(photo.Number)))];
            return new DoingQuestion(DoingWay.Collage, sent, [new PictureToRead(collage.Jpeg, null)],
                current.ToPictureToRead());
        }
        catch (PictureRefusedException)
        {
            return null;
        }
    }

    /// <summary>Uses the original JPEG and any person or animal boxes already known for it.</summary>
    private static CollagePhoto ToCollagePhoto(VisitPhoto one, DateTimeOffset now, TimeZoneInfo zone)
    {
        var time = LocalTimes.Write(one.At, now, zone, "HH:mm:ss.fff zzz");
        var photo = one.Photo.ToPictureToRead();
        return new CollagePhoto(one.Number, time, photo.Jpeg.ToArray(), photo.StripRows,
            one.Marks is { } marks ? [.. marks.Somebody.Select(mark => mark.Mark.Area), .. marks.Animals] : []);
    }
}
