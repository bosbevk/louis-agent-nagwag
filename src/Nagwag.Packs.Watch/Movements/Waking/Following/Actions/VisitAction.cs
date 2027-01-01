using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.Doing;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.News;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Pictures.Collages;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Actions;

/// <summary>Reads an optional action observation from the captures already kept for this visit.</summary>
internal sealed class VisitAction(AwakeParts parts, WakeLimits limits, DoingLimits room, TimeProvider clock)
{
    private const int MostEarlier = 6;
    private const int LeastEarlier = 2;

    private volatile bool _unsupported;

    /// <summary>What the packets saw, until the watch takes it in.</summary>
    public PacketNewsBox News { get; } = new();

    /// <summary>What somebody was doing, or none when an optional reading cannot be made or used.</summary>
    public async Task<DoingReading?> ReadAsync(StoryLook story, EyePhoto current, CancellationToken stop)
    {
        // An ordinary look asks for it only where a person set that. The photos of every half second bring their own.
        if (!limits.ReadVisitActions || !CanRead(story)) return null;

        stop.ThrowIfCancellationRequested();
        var earlier = story.Photos.ListBefore(current, MostEarlier);
        var next = earlier.Count > 0 ? earlier[^1].Number + 1 : 1;
        var newest = new VisitPhoto(next, current.TakenAt ?? clock.GetUtcNow(), current);
        if (MakeQuestion(earlier, newest) is not { } question) return null;

        try
        {
            return await ReadQuestionAsync(story, earlier, current, question,
                AnswerRoomOf(story, holdsUpWords: true), stop);
        }
        catch (ReadingFailedException)
        {
            // An ordinary look goes ahead without it.
            return null;
        }
    }

    /// <summary>Whether a still's action may be read by this host and its configured reader.</summary>
    public bool CanRead(StoryLook story) =>
        (limits.ReadVisitActions || limits.FastPhotos) && !_unsupported && parts.CanLook && story.CanReadActions;

    /// <summary>The longest one read by this reader may take.</summary>
    public TimeSpan LongestReadBy(StoryLook story) => AnswerRoomOf(story, PacketsHoldUpWords).LongestAnswer;

    /// <summary>
    /// Whether the person's words may wait for a packet. With the photos of every half second they never do.
    /// </summary>
    private bool PacketsHoldUpWords => !limits.FastPhotos;

    /// <summary>What a model is asked about a packet; none when its stills can't make a question.</summary>
    public DoingQuestion? MakeQuestion(VisitPacket packet) =>
        MakeQuestion([.. packet.Earlier.OfType<VisitPhoto>()], packet.Current);

    /// <summary>
    /// Reads a packet's question. None when the model can't tell; a read that fails goes on as a failure, so whoever
    /// asked for it knows.
    /// </summary>
    /// <param name="story">The visit's reader.</param>
    /// <param name="packet">The packet.</param>
    /// <param name="question">What is asked about it.</param>
    /// <param name="stop">The stop of its watch.</param>
    /// <param name="quietChanges">Quiet's count when its watch began, which a newer turn's says nothing of.</param>
    /// <param name="visit">Who is there in the visit its burst began in; left out, the one that goes on.</param>
    public Task<DoingReading?> ReadPacketAsync(StoryLook story, VisitPacket packet, DoingQuestion question,
        CancellationToken stop, int? quietChanges = null, VisitVerdicts? visit = null) =>
        ReadQuestionAsync(story, [.. packet.Earlier.OfType<VisitPhoto>()], packet.Current.Photo, question,
            AnswerRoomOf(story, PacketsHoldUpWords), stop, quietChanges, visit, packet.Current.At);

    /// <summary>
    /// The room for an answer, thinking counted in. One that holds up the person's words is never longer than those
    /// may wait.
    /// </summary>
    private DoingLimits AnswerRoomOf(StoryLook story, bool holdsUpWords)
    {
        var answer = room with
        {
            AnswerTokens = limits.PacketAnswerTokens ?? room.AnswerTokens,
            // A model on this computer answers one thing at a time, so a packet first waits for the looks before it.
            LongestAnswer = limits.ReadsEveryPacket ? room.LongestAnswer * 2 : room.LongestAnswer
        };
        var thinking = story.WithTimeToThink(answer);
        return holdsUpWords && limits.WordsWithin > TimeSpan.Zero && limits.WordsWithin < thinking.LongestAnswer
            ? thinking with { LongestAnswer = limits.WordsWithin }
            : thinking;
    }

    /// <summary>Reads a prepared question and pairs the answer with the exact frames sent.</summary>
    private async Task<DoingReading?> ReadQuestionAsync(StoryLook story, IReadOnlyList<VisitPhoto> earlier,
        EyePhoto current, DoingQuestion made, DoingLimits answer, CancellationToken stop, int? quietChanges = null,
        VisitVerdicts? visit = null, DateTimeOffset? packetAt = null)
    {
        stop.ThrowIfCancellationRequested();
        // Before it is sent, so what is recorded is what went out.
        var judged = await JudgedPacket.FindAsync(story, made, earlier, current, stop, visit);
        var question = story.MakeSmaller(made.WithCloseUps(judged.CloseUps));
        // A question that is too big never goes out, so none of its photos counts as given to the Looking agent.
        if (!story.Allows(question)) throw new ReadingFailedException(ReadingFailure.TooBig);

        // An earlier one that couldn't be drawn isn't in the question. The current one always is.
        foreach (var one in earlier.Where(one => question.Photos.Any(sent => sent.Number == one.Number)))
            story.Passed.Pass(one.Photo, stop, quietChanges);
        story.Passed.Pass(current, stop, quietChanges);
        try
        {
            var reading = story.ReadActionAsync(question, answer, stop);
            if (packetAt is { } newest)
                await parts.Log.Sets.WriteWhenReadAsync(reading, newest, made, question, judged.SawNobody, clock, stop);
            var said = await reading;
            var whole = KeepClear(said);
            var verdict = judged.Judge(said);
            Record(story, current, question, earlier, whole, null, verdict, stop);
            if (packetAt is { } at && said.Count is 1 && !stop.IsCancellationRequested)
                LeaveNews(new PacketNews(current, at, PacketWords.TellDoes(whole), judged.Place, verdict)
                { Visit = visit ?? story.Judge?.Visit, QuietChanges = quietChanges });
            return OneObservation(PacketWords.LeaveOutMoving(whole));
        }
        catch (ReadingFailedException failure)
        {
            // A provider that rejected this request shape is not asked the same way next time, by anybody here.
            if (failure.Why is ReadingFailure.BadRequest) _unsupported = true;
            var unread = judged.Judge(null);
            if (failure.Why is not (ReadingFailure.TooBig or ReadingFailure.BudgetReached))
                Record(story, current, question, earlier, null, failure.Why, unread, stop);
            throw;
        }
    }

    /// <summary>
    /// Leaves what a packet saw of one person for the watch, unless the verdict isn't sure of them or it saw nothing.
    /// </summary>
    private void LeaveNews(PacketNews news)
    {
        if (news.Verdict is not (null or { Verdict: PersonVerdict.Person, Maybes: 0 })) return;

        if (news is not { Does: "", Area: null }) News.Put(news);
    }

    /// <summary>Pairs the exact collage, if any, and the included prior captures with this request's outcome.</summary>
    private static void Record(StoryLook story, EyePhoto current, DoingQuestion question,
        IReadOnlyList<VisitPhoto> earlier, DoingReading? whole, ReadingFailure? failure, WatchVerdict? verdict,
        CancellationToken stop)
    {
        if (story.RecordTestRead is not { } record || stop.IsCancellationRequested) return;

        var prior = question.Photos.Join(earlier, tile => tile.Number, photo => photo.Number,
            (tile, photo) => new WatchActionFrame(photo.Photo, tile.Number)).ToArray();
        var words = OneObservation(whole) is { } observation ? LookWords.TellAction(observation) : null;
        // A plain null would become an empty picture here, not none.
        var collage = question.Way is DoingWay.Separate ? default(ReadOnlyMemory<byte>?) : question.Small[0].Jpeg;
        record(new WatchPhotoRead(current, WatchPhotoStage.Action, null, words)
        {
            Action = new WatchActionRead(collage, prior, failure) { Answer = whole },
            Verdict = verdict,
            Found = story.Judge?.ListFound(current)
        });
    }

    /// <summary>A clear answer with any made-up photo pointers removed; none when it can't tell.</summary>
    private static DoingReading? KeepClear(DoingReading answer) => answer.Seen is DoingSeen.Clear
        ? answer with
        {
            Now = WithoutPointers(answer.Now),
            Steps = [.. answer.Steps.Select(step => step with { What = WithoutPointers(step.What) })]
        }
        : null;

    /// <summary>The one observation the narrator gets of an answer.</summary>
    private static DoingReading? OneObservation(DoingReading? whole)
    {
        if (whole is { Now.Length: > 0 }) return whole with { Steps = [] };

        return whole?.Steps.FirstOrDefault() is { } step ? whole with { Steps = [step] } : null;
    }

    /// <summary>Removes invented labels since none was sent with these frames.</summary>
    private static string WithoutPointers(string words) => LabelsSaid.TakeOutHalf(LabelsSaid.TakeOut(words, [])).Trim();

    /// <summary>The question in the way the limits give; none when too few photos can be sent.</summary>
    private DoingQuestion? MakeQuestion(IReadOnlyList<VisitPhoto> earlier, VisitPhoto newest)
    {
        if (PictureSize.TryRead(newest.Photo.Jpeg.Span) is null) return null;

        var zone = clock.LocalTimeZone;
        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
        return limits.WayOfAPacket is DoingWay.Collage
            ? AskWithCollage(earlier, newest.Photo, now, zone)
            : AskWithWholePhotos(earlier, newest, now, zone);
    }

    /// <summary>
    /// At most as many as the limits give of the photos that can be opened, the newest as the last. Where a film strip
    /// is the way they are the newest in a row, and go on one if it can be drawn; else they are spread evenly.
    /// </summary>
    private DoingQuestion? AskWithWholePhotos(IReadOnlyList<VisitPhoto> earlier, VisitPhoto newest,
        DateTimeOffset now, TimeZoneInfo zone)
    {
        var most = limits.PacketPhotos ?? WakeLimits.PacketPhotosRange.Most;
        var opened = earlier.Where(one => PictureSize.TryRead(one.Photo.Jpeg.Span) is not null).ToArray();
        if (opened.Length < Math.Min(LeastEarlier, most - 1)) return null;

        IReadOnlyList<VisitPhoto> all = [.. opened, newest];
        var isStrip = limits.WayOfAPacket is DoingWay.FilmStrip;
        // A packet has one photo more than a strip, and that oldest one was mostly in the packet before.
        var sent = isStrip ? [.. all.TakeLast(most)] : EvenPick.Of(all, most);
        var oneByOne = new DoingQuestion(DoingWay.Separate,
            [.. sent.Select(one => new DoingPhoto(one.Number, TellTime(one, now, zone), IsWhole: true))],
            [.. sent.Select(one => one.Photo.ToPictureToRead())], Newest: null);
        return isStrip && FilmStripQuestion.Of(sent, zone) is { } strip
            ? strip with { OneByOne = oneByOne }
            : oneByOne;
    }

    /// <summary>The retained frames that could be drawn, followed by the current look's original JPEG.</summary>
    private static DoingQuestion? AskWithCollage(IReadOnlyList<VisitPhoto> earlier, EyePhoto current,
        DateTimeOffset now, TimeZoneInfo zone)
    {
        if (earlier.Count < LeastEarlier) return null;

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
        var photo = one.Photo.ToPictureToRead();
        return new CollagePhoto(one.Number, TellTime(one, now, zone), photo.Jpeg.ToArray(), photo.StripRows,
            one.Marks is { } marks ? [.. marks.Somebody.Select(mark => mark.Mark.Area), .. marks.Animals] : []);
    }

    /// <summary>When it was taken, as the person reads times.</summary>
    private static string TellTime(VisitPhoto one, DateTimeOffset now, TimeZoneInfo zone) =>
        LocalTimes.Write(one.At, now, zone, "HH:mm:ss.fff zzz");
}
