using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;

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
                finder.LongestRow);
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
