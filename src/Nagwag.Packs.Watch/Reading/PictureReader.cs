using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading.Asking;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.Hands;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Pictures.Opening;
using static Nagwag.Packs.Watch.Reading.Failures.WholeAnswer;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// Has a model look at one or several pictures and fill in one form about them, or answer one question about one. It is
/// given the pictures, our fixed words, a question only in a frame, and no tools, and is asked once from here. The
/// client it is asked through may add the framework's principles, and may ask a busy model again within the same time.
/// </summary>
/// <param name="model">The model.</param>
/// <param name="limits">How long it may take, how much is sent and how much answered.</param>
/// <param name="time">The time.</param>
/// <param name="sight">Whether it sees pictures.</param>
/// <param name="refusalOf">What tells why the model's provider turned a request down; left out, nothing does.</param>
public sealed class PictureReader(IChatClient model, ReadingLimits limits, TimeProvider time,
    PictureSight sight = PictureSight.Yes, Func<Exception, ModelRefusal>? refusalOf = null)
{
    /// <summary>What reads a photo with this model, or nothing when there is none.</summary>
    internal static PictureReader? For(Func<IChatClient>? model, ReadingLimits limits, PictureSight sight,
        Func<Exception, ModelRefusal>? refusalOf)
    {
        if (model is null) return null;

        var reading = model();
        // Told as the tools are made, or a photo would be taken and shown before anybody heard of it.
        ArgumentNullException.ThrowIfNull(reading);
        return new PictureReader(reading, limits, TimeProvider.System, sight, refusalOf);
    }

    /// <summary>Whether the model can be asked where things are.</summary>
    public bool GivesPlaces => limits.Places is not null;

    /// <summary>Whether some of its looks are read from a smaller copy than others, so one may show more.</summary>
    public bool HasSmallerLooks => limits is { LookSide: not null, KeepsToLookSide: false };

    /// <summary>Whether the configured model is known to accept pictures.</summary>
    internal bool SeesPictures => sight is PictureSight.Yes;

    /// <summary>Whether these pictures are small enough to be sent together.</summary>
    internal bool Allows(IReadOnlyList<PictureToRead> pictures) => limits.Allows(pictures);

    /// <summary>
    /// How the model is asked when a person set one effort for all its readings, and what was learned of it; none when
    /// each reading says itself how hard it may think.
    /// </summary>
    internal LeastThinking? Thinking { get; } = LeastThinking.For(limits);

    /// <summary>
    /// What the model says these JPEGs show, numbered from 1 in the order they are given. When they aren't read, a
    /// <see cref="ReadingFailedException"/> says why, but whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public Task<PictureReading> ReadAsync(IReadOnlyList<PictureToRead> pictures,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(pictures));
        pictures = [.. pictures.Select(one => Fit(one))];
        return ThinkAsync(effort => SendAsync(pictures, () => ReadingRequest.Build(pictures, limits).With(effort),
            answer => Believe(ReadingForm.Read(WholeTextOf(answer), pictures.Count, limits)),
            limits.TimeFor(pictures.Count), cancellationToken));
    }

    /// <summary>
    /// Who a small copy of this JPEG shows at first sight, asked for with no tools and this much thinking. A model that
    /// gives places puts a box round each of them on that same copy. It fails and is stopped as a reading is.
    /// </summary>
    public Task<FirstSight> ReadFirstAsync(PictureToRead picture, ReasoningEffort effort,
        CancellationToken cancellationToken)
    {
        PlaceScale? seen = null;
        return SendAsync([picture], () =>
        {
            var side = Math.Min(limits.FirstSide, limits.LookSide ?? limits.FirstSide);
            var small = FirstRequest.SmallCopyOf(picture, side);
            seen = FindScale(small);
            return FirstRequest.Build(small, limits, effort, seen);
        }, answer =>
        {
            // The boxes stand last, so an answer that ran out of room in them has all that is told.
            var isCutInBoxes = seen is not null && answer.FinishReason == ChatFinishReason.Length;
            return FirstForm.Read(isCutInBoxes ? answer.Text : WholeTextOf(answer), seen);
        }, limits.TimeFor(pictures: 1), cancellationToken);
    }

    /// <summary>
    /// The same of one JPEG, with each person in it listed by themselves and held against these of earlier pictures.
    /// A model that gives places says where they are in the same answer, and where anything else is that is worth a
    /// closer look.
    /// </summary>
    public Task<LookReading> ReadLookAsync(PictureToRead picture, IReadOnlyList<ListedPerson> listed,
        CancellationToken cancellationToken)
    {
        picture = Fit(picture);
        var seen = FindScale(picture);
        var compares = listed.Count > 0;
        var longest = limits.TimeFor(pictures: 1) + ReadingLimits.TimeForPeople;
        return ThinkAsync(effort => SendAsync([picture], () =>
            PeopleRequest.Build(picture, listed, limits, seen).With(effort), answer =>
        {
            // The lists stand last, so an answer that ran out of room in one has the whole reading.
            var look = answer.FinishReason == ChatFinishReason.Length
                ? PeopleForm.ReadCut(answer.Text, compares, limits, seen)
                : PeopleForm.Read(WholeTextOf(answer), compares, limits, seen);
            return look with { Reading = Believe(look.Reading) };
        }, seen is null ? longest : longest + ReadingLimits.TimeForPlaces, cancellationToken));
    }

    /// <summary>
    /// Who and what the newest of these pictures shows, in the short form, for whoever follows what goes on. An answer
    /// that ran out of room counts as far as it came. It fails and is stopped as a reading is.
    /// </summary>
    public Task<StoryReading> ReadStoryAsync(StoryQuestion question, StoryLimits room,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<PictureToRead> pictures = [.. question.Pictures.Select(one => one.Picture)];
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(question));
        PlaceScale? scale = null;
        // A person may have set more time for one picture than for several, and close-ups never take any of it away.
        var (alone, together) = (limits.TimeFor(pictures.Count),
            limits.TimeFor(pictures.Count + question.CloseUps.Count));
        return SendAsync([.. pictures, .. question.CloseUps.Select(one => one.Picture)], () =>
        {
            var sent = (question.IsSmaller || limits.KeepsToLookSide) && limits.LookSide is { } side
                ? SmallerPictures.MakeSmaller(question, side)
                : question;
            scale = FindScale(sent.Pictures[^1].Picture);
            return StoryRequest.Build(sent, room, scale);
        }, answer =>
        {
            var isWhole = answer.FinishReason != ChatFinishReason.Length;
            var story = StoryForm.Read(isWhole ? WholeTextOf(answer) : answer.Text, room, scale);
            return IsBlindTo(story) ? story with { Count = null } : story;
        }, alone > together ? alone : together, cancellationToken);
    }

    /// <summary>
    /// Who the model sees in this one picture, asked by itself with its close-ups and with nothing said of earlier
    /// ones. It fails and is stopped as a reading is.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <param name="closeUps">The close-ups of places in it.</param>
    /// <param name="isSmaller">Whether a smaller copy is enough, as with a look.</param>
    /// <param name="effort">How much the model may think.</param>
    /// <param name="cancellationToken">What calls it off.</param>
    internal Task<CountReading> ReadCountAsync(PictureToRead picture, IReadOnlyList<CloseUp> closeUps, bool isSmaller,
        ReasoningEffort effort, CancellationToken cancellationToken)
    {
        var (alone, together) = (limits.TimeFor(pictures: 1), limits.TimeFor(1 + closeUps.Count));
        return SendAsync([picture, .. closeUps.Select(one => one.Picture)],
            () => CountRequest.Build(Fit(picture, isSmaller), closeUps, effort), answer =>
            {
                var reading = CountForm.Read(WholeTextOf(answer));
                // One nobody tried that names nothing may not see at all.
                var isBlind = sight == PictureSight.Untried && reading is { People: 0, What: "" };
                return isBlind ? reading with { Seen = null } : reading;
            }, alone > together ? alone : together, cancellationToken);
    }

    /// <summary>
    /// What this close-up of one person shows in their hands, thought about this hard. It fails and is stopped as a
    /// reading is.
    /// </summary>
    internal Task<HandsReading> ReadHandsAsync(PictureToRead closeUp, ReasoningEffort effort,
        CancellationToken cancellationToken) =>
        SendAsync([closeUp], () => HandsRequest.Build(closeUp).With(effort),
            answer => HandsForm.Read(WholeTextOf(answer)), HandsForm.LongestAnswer, cancellationToken);

    /// <summary>
    /// What the model says was done over the small photos of this question. An answer that ran out of room counts as
    /// far as it came. It takes no longer than <paramref name="room"/> gives, and else fails and is stopped as a
    /// reading is.
    /// </summary>
    public Task<DoingReading> ReadDoingAsync(DoingQuestion question, DoingLimits room,
        CancellationToken cancellationToken)
    {
        if (!question.HasItsPictures) throw new ArgumentException(null, nameof(question));

        return SendAsync(question.ListPictures(), () => DoingRequest.Build(question, room), answer =>
        {
            var isWhole = answer.FinishReason != ChatFinishReason.Length;
            return DoingForm.Read(isWhole ? WholeTextOf(answer) : answer.Text, question.Photos, room);
        }, room.LongestAnswer, cancellationToken);
    }

    /// <summary>
    /// The same question with each of its pictures no longer than a look's may be, and the earlier photos of one by one
    /// no longer than theirs; as it is when nobody set a size. A film strip keeps the size it was drawn at.
    /// </summary>
    internal DoingQuestion MakeSmaller(DoingQuestion question)
    {
        // Its photos are small on it already, and smaller still nobody would be seen in them.
        if (question.Way is DoingWay.FilmStrip) return question;

        // A collage is one picture with all the photos in it, so the size of an earlier photo never holds for it.
        var earlier = question.Way is DoingWay.Separate ? limits.EarlierSide ?? limits.LookSide : limits.LookSide;
        return question with
        {
            Small = [.. question.Small.SkipLast(1).Select(one => SmallerPictures.Fit(one, earlier)),
                SmallerPictures.Fit(question.Small[^1], limits.LookSide)],
            Newest = question.Newest is { } newest ? SmallerPictures.Fit(newest, limits.LookSide) : null
        };
    }

    /// <summary>
    /// This room with as much time as one picture may take, where a person has the model think; else as it is.
    /// </summary>
    internal DoingLimits WithTimeToThink(DoingLimits room) =>
        limits.Effort is not (null or ReasoningEffort.None) && limits.OnePicture > room.LongestAnswer
            ? room with { LongestAnswer = limits.OnePicture }
            : room;

    /// <summary>
    /// Whether a model nobody tried says that nobody is there and names nothing it saw, as one that can't see does.
    /// </summary>
    private bool IsBlindTo(StoryReading story) => sight == PictureSight.Untried &&
        story is { MostPeople: 0, Others.Count: 0, Changed: "" };

    /// <summary>
    /// How the model counts places in this picture, when it can be asked for them; none when it gives none, or when
    /// the picture's size can't be read. It is then looked at without them.
    /// </summary>
    private PlaceScale? FindScale(PictureToRead picture) =>
        limits.Places is { } places && PictureSize.TryRead(picture.Jpeg.Span) is { } size &&
        size.Height > picture.StripRows
            ? places.ScaleFor(size.Width, size.Height, size.Height - picture.StripRows)
            : null;

    /// <summary>
    /// The reading as far as this model is believed. One nobody tried may not see at all and fill in the form from
    /// nothing, so when it names nothing it saw, that nobody is there is only that it can't tell.
    /// </summary>
    private PictureReading Believe(PictureReading reading) =>
        sight == PictureSight.Untried && reading is { Seen.Count: 0, People: PeopleSeen.None }
            ? reading with { People = PeopleSeen.CannotTell }
            : reading;

    /// <summary>The question in these words, held to its room; none when they ask nothing.</summary>
    public PictureQuestion? QuestionFrom(string? words) => PictureQuestion.From(words, limits);

    /// <summary>
    /// What the model answers to this question about this JPEG. It fails and is stopped as a reading is, and the model
    /// is told of no reading before it.
    /// </summary>
    public Task<PictureAnswer> AskAsync(PictureToRead picture, PictureQuestion question,
        CancellationToken cancellationToken)
    {
        picture = Fit(picture);
        return ThinkAsync(effort => SendAsync([picture],
            () => AskingRequest.Build(picture, question, limits).With(effort),
            answer => AnswerForm.Read(WholeTextOf(answer), limits), limits.TimeFor(pictures: 1), cancellationToken));
    }

    /// <summary>The picture as it is sent: smaller where a look says so, and else only where every one is.</summary>
    private PictureToRead Fit(PictureToRead picture, bool isSmaller = false) =>
        SmallerPictures.Fit(picture, isSmaller || limits.KeepsToLookSide ? limits.LookSide : null);

    /// <summary>Asks with the effort a person set for all readings, or without a word about thinking.</summary>
    private Task<T> ThinkAsync<T>(Func<ReasoningEffort?, Task<T>> ask) =>
        Thinking is { } thinking ? thinking.ReadAsync(effort => ask(effort)) : ask(null);

    /// <summary>
    /// Sends the model one request about these pictures and reads its answer. This time counts from when the model
    /// begins on it, and a wait before that has a limit of its own.
    /// </summary>
    private async Task<T> SendAsync<T>(IReadOnlyList<PictureToRead> pictures, Func<ReadingRequest> build,
        Func<ChatResponse, T> read, TimeSpan longest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!limits.Allows(pictures)) throw new ReadingFailedException(ReadingFailure.TooBig);

        using var bound = new ReadingTime(longest, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, bound.Token);
        try
        {
            var request = limits.Effort is null ? build() : build().WithRoomToThink();
            var asked = model.GetResponseAsync(request.Messages, request.Options, either.Token);
            // A model that takes no notice of the stop is left behind.
            return read(await asked.WaitAsync(either.Token));
        }
        // Looked at first, since the time may be up by now as well.
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        // What went wrong isn't kept underneath, since its words may be the model's.
        catch (Exception failure) when (failure is not ReadingFailedException)
        {
            throw new ReadingFailedException(WhyOf(failure));
        }
    }

    /// <summary>
    /// Why the model gave no answer, by the kind of error alone. The caller's own stop never gets here, so only a time
    /// that is up, ours or the client's own, ends anything.
    /// </summary>
    private ReadingFailure WhyOf(Exception failure) => failure switch
    {
        OperationCanceledException => ReadingFailure.TimedOut,
        _ => refusalOf?.Invoke(failure) switch
        {
            ModelRefusal.BadRequest or ModelRefusal.TooLong => ReadingFailure.BadRequest,
            ModelRefusal.CreditUsedUp => ReadingFailure.NoCredit,
            ModelRefusal.BudgetReached => ReadingFailure.BudgetReached,
            _ => ReadingFailure.ModelFailed
        }
    };
}
