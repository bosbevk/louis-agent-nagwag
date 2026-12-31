using System.Globalization;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Bursts;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Following;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>
/// Writes what came of each time the AI was woken, or should have been, as one line. None is a warning, since a warning
/// would land on the person's screen, and a log that can't take a line costs that line alone.
/// </summary>
internal sealed class AwakeLog(ILogger log)
{
    /// <summary>Writes how a turn ended that ran to its end.</summary>
    public void Write(DateTimeOffset movementAt, AwakeLogMessage outcome)
    {
        var woken = new AwakeHoles(UtcLogTime.Write(movementAt), MessageText.Template(outcome));
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Woken, woken));
    }

    /// <summary>Writes that the person got a short line that the watching goes on, by its kind and time.</summary>
    public void Write(DateTimeOffset at, SignKind kind)
    {
        var message = kind switch
        {
            SignKind.StillLooking => AwakeLogMessage.StillLooking,
            SignKind.StillCannotSee => AwakeLogMessage.StillCannotSee,
            _ => AwakeLogMessage.SensorsQuiet
        };
        var sign = new AwakeHoles(UtcLogTime.Write(at), MessageText.Template(message));
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Sign, sign));
    }

    /// <summary>Writes the longest a visit had no line for the person while a sensor noticed something.</summary>
    public void WriteSilence(TimeSpan longest)
    {
        var silence = new SilenceHoles((long)longest.TotalMilliseconds);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.LongestSilence, silence));
    }

    /// <summary>Writes why nobody could say what moved.</summary>
    public void Write(DateTimeOffset movementAt, NoLook why)
    {
        var unseen = new AwakeHoles(UtcLogTime.Write(movementAt), why.Wire());
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.NotSeen, unseen));
    }

    /// <summary>Writes a fault by its kind alone, since its words may hold anything.</summary>
    public void WriteFault(DateTimeOffset movementAt, Exception fault)
    {
        var lost = new AwakeFaultHoles(UtcLogTime.Write(movementAt), fault.GetType().Name);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Fault, lost));
    }

    /// <summary>
    /// Writes what was wrong with the form about a turn's photo, that a cut of it failed, and why its people have their
    /// numbers.
    /// </summary>
    public void WritePhoto(DateTimeOffset movementAt, TurnEnd end)
    {
        WriteFormFaults(movementAt, end.FormFaults, end.RefusedShape);
        WriteCutFault(movementAt, end.CutFault);
        WriteNumbers(movementAt, end);
        WriteShortList(movementAt, end);
    }

    /// <summary>
    /// Writes how many people were counted, listed and boxed in a turn's photo, when those don't add up or something
    /// was told of a photo with nobody on its list. An empty place with nothing new isn't worth a line.
    /// </summary>
    private void WriteShortList(DateTimeOffset movementAt, TurnEnd end)
    {
        if (end is not { Seen: { } photo, Reading.People: var counted, Names.Count: var listed }) return;

        var least = counted switch
        {
            PeopleSeen.MoreThanOne => 2,
            PeopleSeen.None when end.Finding is not Finding.SomethingNew => 0,
            _ => 1
        };
        // A reader that gives no places boxes nobody, and lacks nothing by that.
        var boxed = end.Marks?.People ?? listed;
        if (listed >= least && boxed >= listed) return;

        var people = new PeopleCountedHoles(UtcLogTime.Write(photo.TakenAt ?? movementAt), counted.Wire(), listed,
            end.Marks?.People ?? 0);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PeopleShort, people));
    }

    /// <summary>
    /// Writes which of the form's rules an answer broke, in fixed words, and what one with nothing in it held; nothing
    /// when it broke none.
    /// </summary>
    private void WriteFormFaults(DateTimeOffset movementAt, IReadOnlyList<FormFault> faults, string? shape)
    {
        if (faults.Count == 0) return;

        string?[] parts = [string.Join(", ", faults.Select(fault => fault.Wire())), shape];
        var words = string.Join(": ", parts.OfType<string>());
        var wrong = new AwakeFaultHoles(UtcLogTime.Write(movementAt), words);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.FormWrong, wrong));
    }

    /// <summary>Writes that a closer look's cut failed, by the fault's name alone; nothing when none did.</summary>
    private void WriteCutFault(DateTimeOffset movementAt, string? fault)
    {
        if (fault is null) return;

        var failed = new AwakeFaultHoles(UtcLogTime.Write(movementAt), fault);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.CutFailed, failed));
    }

    /// <summary>
    /// Writes why each person of a turn's photo has the number they have, or none yet, and nothing else of them. A
    /// photo without a time of its own has the movement's.
    /// </summary>
    private void WriteNumbers(DateTimeOffset movementAt, TurnEnd end)
    {
        if (end.Seen is not { } photo) return;

        var takenAt = UtcLogTime.Write(photo.TakenAt ?? movementAt);
        foreach (var person in end.Names ?? [])
        {
            Guard(() =>
            {
                if (person.Number is { } number)
                {
                    var known = new NumberHoles(takenAt, number, person.Why.Wire());
                    log.Log(LogLevel.Information, AwakeLogMessage.Number, known);
                    return;
                }

                var waits = new WaitingHoles(takenAt, person.Why.Wire());
                log.Log(LogLevel.Information, AwakeLogMessage.NoNumber, waits);
            });
        }
    }

    /// <summary>
    /// Writes of each person in a look their number, where and how they are and what the visit counts as new, and how
    /// many photos before it were skipped. It holds only fixed choices, and none of a model's own words.
    /// </summary>
    public void WriteLook(DateTimeOffset movementAt, FollowedLook look)
    {
        var takenAt = UtcLogTime.Write(look.Seen.Seen?.TakenAt ?? movementAt);
        if (look.Skipped > 0)
        {
            var skipped = new SkippedHoles(takenAt, look.Skipped);
            Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Skipped, skipped));
        }

        var news = look.InRoom.Untold.Where(step => step.At == look.InRoom.At).ToLookup(step => step.Who);
        var inIt = look.InRoom.People.Zip(look.InRoom.Reading.Persons).ToList();
        foreach (var (person, read) in inIt)
        {
            var number = person.Number is { } known
                ? known.ToString(CultureInfo.InvariantCulture)
                : MessageText.Template(AwakeLogMessage.Unnumbered);
            var seen = new PersonSeenHoles(takenAt, number, read.Spot.Wire(), read.Posture.Wire(),
                KindsOf(news[person.TellName()]));
            Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PersonSeen, seen));
        }

        var names = inIt.Select(pair => pair.First.TellName()).ToHashSet();
        var others = news.Where(steps => !names.Contains(steps.Key)).SelectMany(steps => steps).ToList();
        if (others.Count == 0) return;

        var beside = new BesideThemHoles(takenAt, KindsOf(others));
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.BesideThem, beside));
    }

    /// <summary>Writes how many photos of the visit before were let go unread; nothing when there were none.</summary>
    public void WriteLetGo(int unread)
    {
        if (unread == 0) return;

        var photos = new UnreadHoles(unread);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.LetGoUnread, photos));
    }

    /// <summary>Writes why a burst of stills ended and what it came to, in counts alone.</summary>
    public void WriteBurst(DateTimeOffset photoAt, PacketEnd why, PacketTally tally)
    {
        var burst = new PacketBurstHoles(UtcLogTime.Write(photoAt), why.Wire(), tally.Stills, tally.Read, tally.Failed,
            tally.DroppedPackets, tally.MissedCheckpoints, tally.NotLooked, tally.DetectorFailures);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PacketBurst, burst));
        var passed = new PassedOverHoles(burst.PhotoAtUtc, tally.PassedOver);
        if (passed.Passed > 0) Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PassedOver, passed));
        if (tally is { Missing: 0, LeftOut: 0 }) return;

        var gone = tally.WhyMissing is { Count: > 0 } reasons
            ? string.Join(", ", reasons.Select(reason => reason.Wire()))
            : MessageText.Template(AwakeLogMessage.NoReason);
        var lost = new PhotosLostHoles(burst.PhotoAtUtc, tally.Missing, gone, tally.LeftOut);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.PhotosLost, lost));
    }

    /// <summary>Writes how many photos of an event were lost, each reason once.</summary>
    public void WriteLost(DateTimeOffset eventAt, IReadOnlyList<PhotoLoss> losses)
    {
        foreach (var loss in losses)
        {
            var lost = new LostHoles(UtcLogTime.Write(eventAt), loss.Photos, loss.Cause.Wire(),
                UtcLogTime.Write(loss.At));
            var message = loss.Photos == 0 ? AwakeLogMessage.MayBeLost : AwakeLogMessage.Lost;
            Guard(() => log.Log(LogLevel.Information, message, lost));
        }
    }

    /// <summary>Writes why the watch goes on with single photos.</summary>
    public void WriteSingles(DateTimeOffset at, StreamTrouble why)
    {
        var singles = new AwakeHoles(UtcLogTime.Write(at), why.Wire());
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Singles, singles));
    }

    /// <summary>The kinds of these steps, and whether each is one made again. Whom they are about stays out.</summary>
    private static string KindsOf(IEnumerable<RoomStep> steps)
    {
        var kinds = steps.Select(step => (Kind: Enum.GetName(step.Kind)!, step.IsRepeat))
            .Select(step => step.IsRepeat
                ? MessageText.Format(AwakeLogMessage.Again, new AgainHoles(step.Kind))
                : step.Kind).Distinct().ToList();
        return kinds.Count == 0 ? MessageText.Template(AwakeLogMessage.NoNews) : string.Join(", ", kinds);
    }

    /// <summary>Writes that another Eye ended it all.</summary>
    public void WriteAnotherEye() => Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.AnotherEye));

    /// <summary>Writes something, and takes whatever goes wrong with that.</summary>
    private static void Guard(Action write)
    {
        try
        {
            write();
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }
}
