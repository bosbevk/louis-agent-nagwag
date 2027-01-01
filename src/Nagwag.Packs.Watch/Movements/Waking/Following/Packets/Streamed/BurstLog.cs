using System.Globalization;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Timing;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Rows;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>Writes what came of the watch's bursts of photos, and which photos were lost, in counts alone.</summary>
/// <param name="log">Where the lines go. One it can't take is lost, and nothing else.</param>
internal sealed class BurstLog(ILogger log)
{
    /// <summary>Writes why a burst of stills ended and what it came to.</summary>
    public void WriteBurst(DateTimeOffset photoAt, PacketEnd why, PacketTally tally)
    {
        var burst = new PacketBurstHoles(UtcLogTime.Write(photoAt), why.Wire(), tally.Stills, tally.Read, tally.Failed,
            tally.DroppedPackets, tally.MissedCheckpoints, tally.NotLooked, tally.DetectorFailures);
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PacketBurst, burst));
        if (tally.Finder is { } finder)
        {
            var looked = new FinderCountHoles(burst.PhotoAtUtc, finder.Came, finder.Looked, burst.NotLooked,
                finder.LongestRow, TellEmptyAfter(finder));
            AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.FinderCount, looked));
        }

        var passed = new PassedOverHoles(burst.PhotoAtUtc, tally.PassedOver);
        if (passed.Passed > 0)
            AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PassedOver, passed));
        if (tally is { Missing: 0, LeftOut: 0 }) return;

        var gone = tally.WhyMissing is { Count: > 0 } reasons
            ? string.Join(", ", reasons.Select(reason => reason.Wire()))
            : MessageText.Template(AwakeLogMessage.NoReason);
        var lost = new PhotosLostHoles(burst.PhotoAtUtc, tally.Missing, gone, tally.LeftOut);
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PhotosLost, lost));
    }

    /// <summary>
    /// Writes what became of the photos that came after the last burst, or in a chat with none. The finder looks at no
    /// more of them.
    /// </summary>
    public void WriteRest(FinderCount? rest)
    {
        if (rest is not { Came: > 0 }) return;

        var looked = rest.Looked;
        var holes = new FinderRestHoles(rest.Came, looked, rest.Came - looked, rest.LongestRow, TellEmptyAfter(rest));
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.FinderRest, holes));
    }

    /// <summary>
    /// Writes how long one photo waited for the person finder and how long its look took, to a hundredth of a second,
    /// how often a look at it was stopped and done again, and how many animals on it are part of the view.
    /// </summary>
    public void WriteLook(RowLook look)
    {
        var photoAt = look.Photo.TakenAt is { } at ? UtcLogTime.Write(at)
            : MessageText.Template(AwakeLogMessage.NoTime);
        var outcome = look.WasLookedAt ? AwakeLogMessage.LookedAt : AwakeLogMessage.NotLookedAt;
        var holes = new RowLookHoles(photoAt, Tell(look.Waited), Tell(look.Took), MessageText.Template(outcome),
            look.Stopped, look.PartOfView);
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.RowLook, holes));

        static string Tell(TimeSpan time) => time.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Writes what one read of the Eye's queue brought, its time, how old its newest photo was, and whether the camera
    /// was open when something moved.
    /// </summary>
    public void WriteRead(KeptGroup group, TimeSpan took, bool wasOpen)
    {
        var photos = group.Parts.Where(part => part.Photo is not null).ToList();
        var newest = MessageText.Template(AwakeLogMessage.NoneCame);
        if (photos is [.., var last])
        {
            // The Eye said its age as the read went out, so the way here comes on top.
            var age = new SilenceHoles((long)(last.Age + took).TotalMilliseconds);
            newest = MessageText.Format(AwakeLogMessage.NewestAge, age);
        }

        var camera = wasOpen ? AwakeLogMessage.CameraOpen : AwakeLogMessage.CameraClosed;
        var read = new QueueReadHoles(photos.Count, photos.Sum(part => (long)part.Photo!.Jpeg.Length),
            (long)took.TotalMilliseconds, newest, MessageText.Template(camera));
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.QueueRead, read));
    }

    /// <summary>
    /// Writes whom only the row of waiting photos found in this one, and how late; nothing when nobody is in it or a
    /// look waited for it.
    /// </summary>
    public void WriteOnlyInTheRow(EyePhoto photo, StillFinds finds, TimeProvider clock)
    {
        if (finds is not { IsOnlyTheRows: true, Boxes.Count: > 0 }) return;

        // The steady clock where it can be, since the Eye's own may be off.
        var at = photo.TakenAt ?? clock.GetUtcNow();
        var late = photo.CameAt is { } came ? clock.GetElapsedTime(came) : clock.GetUtcNow() - at;
        var people = finds.Boxes.Count(box => box.Kind is SpottedKind.Person);
        var found = new OnlyInTheRowHoles(UtcLogTime.Write(at), people, finds.Boxes.Count - people, ToATenth(late));
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.OnlyInTheRow, found));
    }

    /// <summary>How many seconds after the last photo none waited any more, to a tenth.</summary>
    private static string TellEmptyAfter(FinderCount finder) => finder.EmptyAfter is { } after
        ? ToATenth(after)
        : MessageText.Template(AwakeLogMessage.StillWaiting);

    private static string ToATenth(TimeSpan time) => time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Writes how many photos of an event were lost, each reason once.</summary>
    public void WriteLost(DateTimeOffset eventAt, IReadOnlyList<PhotoLoss> losses)
    {
        foreach (var loss in losses)
        {
            var lost = new LostHoles(UtcLogTime.Write(eventAt), loss.Photos, loss.Cause.Wire(),
                UtcLogTime.Write(loss.At));
            var message = loss.Photos == 0 ? AwakeLogMessage.MayBeLost : AwakeLogMessage.Lost;
            AwakeLog.Guard(() => log.Log(LogLevel.Information, message, lost));
        }
    }

    /// <summary>Writes why the watch goes on with single photos.</summary>
    public void WriteSingles(DateTimeOffset at, StreamTrouble why)
    {
        var singles = new AwakeHoles(UtcLogTime.Write(at), why.Wire());
        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Singles, singles));
    }
}
