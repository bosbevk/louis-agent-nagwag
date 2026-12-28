using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Asking;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// Has a model look at one or several pictures and fill in one form about them, or answer one question about one. It is
/// given the pictures, our fixed words, a question only in a frame, and no tools, and is asked once from here. The
/// client it is asked through may add the framework's principles, and may ask a busy model again within the same time.
/// </summary>
public sealed class PictureReader(IChatClient model, ReadingLimits limits, TimeProvider time,
    PictureSight sight = PictureSight.Yes)
{
    /// <summary>
    /// What the model says these JPEGs show, numbered from 1 in the order they are given. When they aren't read, a
    /// <see cref="ReadingFailedException"/> says why, but whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public Task<PictureReading> ReadAsync(IReadOnlyList<ReadOnlyMemory<byte>> pictures,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(pictures));
        return SendAsync(pictures, () => ReadingRequest.Build(pictures, limits),
            answer => Believe(ReadingForm.Read(answer, pictures.Count, limits)), limits.TimeFor(pictures.Count),
            cancellationToken);
    }

    /// <summary>
    /// The same of one JPEG, with each person in it listed by themselves and held against these of earlier pictures.
    /// </summary>
    public Task<LookReading> ReadLookAsync(ReadOnlyMemory<byte> jpeg, IReadOnlyList<ListedPerson> listed,
        CancellationToken cancellationToken) =>
        SendAsync([jpeg], () => PeopleRequest.Build(jpeg, listed, limits), answer =>
        {
            var look = PeopleForm.Read(answer, listed.Count > 0, limits);
            return look with { Reading = CountListed(Believe(look.Reading), look.Persons.Count) };
        }, limits.TimeFor(pictures: 1) + ReadingLimits.TimeForPeople, cancellationToken);

    /// <summary>
    /// The reading, counting at least this many people. When the form's own count and its list disagree, the one that
    /// says more people counts, so nobody is lost between them.
    /// </summary>
    private static PictureReading CountListed(PictureReading reading, int listed) => (listed, reading.People) switch
    {
        (0, _) or (1, PeopleSeen.MoreThanOne) => reading,
        (1, _) => reading with { People = PeopleSeen.One },
        _ => reading with { People = PeopleSeen.MoreThanOne }
    };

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
    public Task<PictureAnswer> AskAsync(ReadOnlyMemory<byte> jpeg, PictureQuestion question,
        CancellationToken cancellationToken) =>
        SendAsync([jpeg], () => AskingRequest.Build(jpeg, question, limits), answer => AnswerForm.Read(answer, limits),
            limits.TimeFor(pictures: 1), cancellationToken);

    /// <summary>Sends the model one request about these pictures, within this time, and reads its answer.</summary>
    private async Task<T> SendAsync<T>(IReadOnlyList<ReadOnlyMemory<byte>> pictures, Func<ReadingRequest> build,
        Func<string, T> read, TimeSpan longest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!limits.Allows(pictures)) throw new ReadingFailedException(ReadingFailure.TooBig);

        using var bound = new CancellationTokenSource(longest, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, bound.Token);
        try
        {
            var request = build();
            var asked = model.GetResponseAsync(request.Messages, request.Options, either.Token);
            // A model that takes no notice of the stop is left behind.
            return read(WholeTextOf(await asked.WaitAsync(either.Token)));
        }
        // Looked at first, since the time may be up by now as well.
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (ReadingFailedException)
        {
            throw;
        }
        // What went wrong isn't kept underneath, since its words may be the model's.
        catch (Exception failure)
        {
            throw new ReadingFailedException(WhyOf(failure));
        }
    }

    /// <summary>The words of this answer, once the model came to the end of it.</summary>
    private static string WholeTextOf(ChatResponse answer)
    {
        if (answer.FinishReason == ChatFinishReason.ContentFilter)
            throw new ReadingFailedException(ReadingFailure.Refused);
        if (answer.FinishReason == ChatFinishReason.Length)
            throw new ReadingFailedException(ReadingFailure.CutShort);

        return answer.Text;
    }

    /// <summary>Why the model gave no answer, by the kind of error alone.</summary>
    private static ReadingFailure WhyOf(Exception failure) =>
        // The caller's own stop never gets here, so only a time that is up, ours or the client's own, ends anything.
        failure is OperationCanceledException ? ReadingFailure.TimedOut : ReadingFailure.ModelFailed;
}
