using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// Has a model look at one or several pictures and fill in one form about them. It is given the pictures and our fixed
/// words, and no tools, and is asked once from here. The client it is asked through may add the framework's principles,
/// and may ask a busy model again within the same time.
/// </summary>
public sealed class PictureReader(IChatClient model, ReadingLimits limits, TimeProvider time)
{
    /// <summary>
    /// What the model says these JPEGs show, numbered from 1 in the order they are given. When they aren't read, a
    /// <see cref="ReadingFailedException"/> says why, but whoever stops it themselves gets their own cancellation back.
    /// </summary>
    public async Task<PictureReading> ReadAsync(IReadOnlyList<PictureToRead> pictures,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(pictures));
        cancellationToken.ThrowIfCancellationRequested();
        if (!limits.Allows(pictures)) throw new ReadingFailedException(ReadingFailure.TooBig);

        using var bound = new CancellationTokenSource(limits.TimeFor(pictures.Count), time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, bound.Token);
        try
        {
            var request = ReadingRequest.Build(pictures, limits);
            var asked = model.GetResponseAsync(request.Messages, request.Options, either.Token);
            // A model that takes no notice of the stop is left behind.
            return Read(await asked.WaitAsync(either.Token), pictures.Count);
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

    /// <summary>The reading in this answer, once the model came to the end of it.</summary>
    private PictureReading Read(ChatResponse answer, int pictures)
    {
        if (answer.FinishReason == ChatFinishReason.ContentFilter)
            throw new ReadingFailedException(ReadingFailure.Refused);
        if (answer.FinishReason == ChatFinishReason.Length)
            throw new ReadingFailedException(ReadingFailure.CutShort);

        return ReadingForm.Read(answer.Text, pictures, limits);
    }

    /// <summary>
    /// Why the model gave no answer, by the kind of error alone. The caller's own stop never gets here, so only a time
    /// that is up, ours or the client's own, ends anything.
    /// </summary>
    private static ReadingFailure WhyOf(Exception failure) =>
        failure is OperationCanceledException ? ReadingFailure.TimedOut : ReadingFailure.ModelFailed;
}
