using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Sets;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Reading.Doing.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Actions;

/// <summary>
/// Writes how each set of photos went to the Looking agent, and how long its reading took. Nothing of the pictures or
/// of the answer is in it.
/// </summary>
/// <param name="log">Where the lines go. One it can't take is lost, and nothing else.</param>
internal sealed class PhotoSetLog(ILogger log)
{
    /// <summary>Waits for the reading of one set and writes its line; none when it was called off.</summary>
    /// <param name="reading">The reading, which began just now. Its fault is left to whoever asked for it.</param>
    /// <param name="newestAt">When its newest photo was taken.</param>
    /// <param name="sent">The question as it went out.</param>
    /// <param name="whyNoCloseUp">Why it has no close-up, if it has none.</param>
    /// <param name="clock">What measures how long it took, with the wait for its turn.</param>
    /// <param name="stop">What calls it off.</param>
    public async Task WriteWhenReadAsync(Task reading, DateTimeOffset newestAt, DoingQuestion sent,
        AwakeLogMessage whyNoCloseUp, TimeProvider clock, CancellationToken stop)
    {
        var began = clock.GetTimestamp();
        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (stop.IsCancellationRequested) return;

        var outcome = reading.IsCompletedSuccessfully ? AwakeLogMessage.SetRead : AwakeLogMessage.SetUnread;
        var set = new PhotoSetHoles(UtcLogTime.Write(newestAt), TellWay(sent, whyNoCloseUp),
            MessageText.Template(outcome), (long)clock.GetElapsedTime(began).TotalMilliseconds);
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PhotoSet, set));
    }

    private static string TellWay(DoingQuestion sent, AwakeLogMessage whyNoCloseUp) => sent.Way switch
    {
        DoingWay.Collage => MessageText.Template(AwakeLogMessage.OneCollage),
        DoingWay.FilmStrip => TellStrip(sent, whyNoCloseUp),
        _ => TellSinglePictures(sent.Photos.Count)
    };

    /// <summary>A strip by its rows, and why it is without a close-up when it is.</summary>
    private static string TellStrip(DoingQuestion sent, AwakeLogMessage whyNoCloseUp)
    {
        var count = sent.Photos.Count;
        var columns = sent.Columns ?? count;
        var rows = new StripRowsHoles((count + columns - 1) / columns, columns);
        var told = columns < count
            ? MessageText.Format(AwakeLogMessage.StripRows, rows)
            : MessageText.Template(AwakeLogMessage.OneRow);
        if (sent.CloseUps.Count > 0)
        {
            var strip = new OneStripHoles(told);
            return MessageText.Format(AwakeLogMessage.OneStrip, strip);
        }

        var alone = new StripAloneHoles(MessageText.Template(whyNoCloseUp), told);
        return MessageText.Format(AwakeLogMessage.StripAlone, alone);
    }

    private static string TellSinglePictures(int count)
    {
        var pictures = new SinglePicturesHoles(count);
        return MessageText.Format(AwakeLogMessage.SinglePictures, pictures);
    }
}
