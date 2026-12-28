using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// The lines that tell a person which Eye the chat is with, a sentence to a line: first what isn't ok and what it can't
/// see, then its pretend parts, its state, what it hasn't got and whether its photo switch is on. Only our own words
/// and the contract's are ever shown, never a text the Eye wrote.
/// </summary>
public static class OpeningLine
{
    /// <summary>The lines for the Eye this read is of, or that nobody could read which one it is.</summary>
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="parts">What the settings say the Eye has. A part it hasn't is never called broken.</param>
    public static string Of(HealthRead opening, EyeParts parts)
    {
        string?[] said = opening.Health is { } health
            ?
            [
                DescribeNotOk(health, parts), DescribeUnseen(health, parts), DescribePretend(health),
                DescribeMissing(parts), DescribeMotors(opening.HasNoMotors), DescribePhotos(health)
            ]
            : [DescribeUnread(opening.Failure!), DescribeMissing(parts)];
        return string.Join('\n', said.Where(line => line is not null));
    }

    /// <summary>What the settings say isn't here; nothing when the Eye has every part.</summary>
    private static string? DescribeMissing(EyeParts parts)
    {
        if (parts.Missing.Count == 0) return null;

        var missing = new NotHereYetHoles(string.Join(", ", parts.Missing.Select(NameOf)));
        return MessageText.Format(BenchUserText.NotHereYet, missing);
    }

    /// <summary>What a person calls this part.</summary>
    private static string NameOf(EyePart part) => MessageText.Template(part switch
    {
        EyePart.MotionSensor => BenchUserText.MotionSensorPart,
        EyePart.Radar => BenchUserText.RadarPart,
        EyePart.HeatCamera => BenchUserText.HeatCameraPart,
        EyePart.Speaker => BenchUserText.SpeakerPart,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, null)
    });

    /// <summary>That the Eye can't turn, since it has no motors; nothing when it has.</summary>
    private static string? DescribeMotors(bool hasNoMotors) =>
        hasNoMotors ? MessageText.Format(BenchUserText.NoMotors) : null;

    /// <summary>That nobody can say which answers are real, with the kind of failure that is due to.</summary>
    private static string DescribeUnread(string failure)
    {
        var unread = new PretendPartsUnreadHoles(failure);
        return MessageText.Format(BenchUserText.PretendPartsUnread, unread);
    }

    /// <summary>Which parts are pretend, or that none is, and the state the Eye is in.</summary>
    private static string DescribePretend(HealthReply health)
    {
        var state = health.State.Wire();
        if (health.PretendParts.Count == 0)
        {
            var nonePretend = new NoPretendPartsHoles(state);
            return MessageText.Format(BenchUserText.NoPretendParts, nonePretend);
        }

        var pretend = new PretendPartsHoles(string.Join(", ", health.PretendParts.Select(part => part.Wire())), state);
        return MessageText.Format(BenchUserText.PretendParts, pretend);
    }

    /// <summary>
    /// That the Eye takes a photo while it watches too, when its switch for that is on; nothing in any other case.
    /// </summary>
    private static string? DescribePhotos(HealthReply health) =>
        health.PicturesInWatching == SwitchState.On ? MessageText.Template(BenchUserText.PhotosWhileWatching) : null;

    /// <summary>The parts that are worse than they should be, each with its reason; nothing when none is.</summary>
    private static string? DescribeNotOk(HealthReply health, EyeParts parts)
    {
        var notOk = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Where(part => !parts.Lacks(part.Part))
            .Select(part => $"{part.Part.Wire()} ({part.Reason!.Value.Wire()})")
            .ToList();
        if (notOk.Count == 0) return null;

        var broken = new PartsNotOkHoles(string.Join(", ", notOk));
        return MessageText.Format(BenchUserText.PartsNotOk, broken);
    }

    /// <summary>
    /// The parts the Eye can't see now, each with the watching that fails; nothing when it sees them all.
    /// </summary>
    private static string? DescribeUnseen(HealthReply health, EyeParts parts)
    {
        var unseen = health.Monitoring
            .SelectMany(fault => fault.Parts, (fault, part) => (Part: part, fault.Monitor))
            .Where(one => !parts.Lacks(one.Part))
            .Select(one => $"{one.Part.Wire()} ({one.Monitor.Wire()})")
            .ToList();
        if (unseen.Count == 0) return null;

        var named = new PartsUnseenHoles(string.Join(", ", unseen));
        return MessageText.Format(BenchUserText.PartsUnseen, named);
    }
}
