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
    /// <param name="made">The question as it was made, before the person finder had its say.</param>
    /// <param name="sent">The question as it went out.</param>
    /// <param name="sawNobody">Whether the person finder looked and saw nobody.</param>
    /// <param name="clock">What measures how long it took, with the wait for its turn.</param>
    /// <param name="stop">What calls it off.</param>
    public async Task WriteWhenReadAsync(Task reading, DateTimeOffset newestAt, DoingQuestion made, DoingQuestion sent,
        bool sawNobody, TimeProvider clock, CancellationToken stop)
    {
        var began = clock.GetTimestamp();
        await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (stop.IsCancellationRequested) return;

        var why = made.Way is not DoingWay.FilmStrip ? AwakeLogMessage.NoStrip
            : sawNobody ? AwakeLogMessage.FinderSawNobody : AwakeLogMessage.NoCloseUp;
        var outcome = reading.IsCompletedSuccessfully ? AwakeLogMessage.SetRead : AwakeLogMessage.SetUnread;
        var set = new PhotoSetHoles(UtcLogTime.Write(newestAt), TellWay(sent, why), MessageText.Template(outcome),
            (long)clock.GetElapsedTime(began).TotalMilliseconds);
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PhotoSet, set));
    }

    private static string TellWay(DoingQuestion sent, AwakeLogMessage why)
    {
        var count = sent.Photos.Count;
        return sent switch
        {
            { Way: DoingWay.Collage } => MessageText.Template(AwakeLogMessage.OneCollage),
            { Way: DoingWay.FilmStrip, Columns: { } columns } when columns < count => MessageText.Format(
                AwakeLogMessage.OneStrip, new StripHoles((count + columns - 1) / columns, columns)),
            { Way: DoingWay.FilmStrip } => MessageText.Template(AwakeLogMessage.OneRowStrip),
            _ => MessageText.Format(AwakeLogMessage.SinglePictures,
                new SinglePicturesHoles(count, MessageText.Template(why)))
        };
    }
}
