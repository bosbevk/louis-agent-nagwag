using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// The one line that tells a person which Eye the chat is with: its pretend parts, its state, whether it can turn and
/// its photo switch is on, what isn't ok and what it can't see. Only the contract's own words are ever shown, never a
/// text the Eye wrote.
/// </summary>
public static class OpeningLine
{
    /// <summary>The line for the Eye this read is of, or that nobody could read which one it is.</summary>
    public static string Of(HealthRead opening) =>
        opening.Health is { } health
            ? Describe(health, opening.HasNoMotors)
            : DescribeUnread(opening.Failure!);

    /// <summary>
    /// The line for this health: what is pretend and the state, then that the Eye can't turn, whether a photo may be
    /// asked for while it watches, what isn't ok and what it can't see, if anything.
    /// </summary>
    private static string Describe(HealthReply health, bool hasNoMotors)
    {
        string?[] said =
        [
            DescribePretend(health), DescribeMotors(hasNoMotors), DescribePhotos(health), DescribeNotOk(health),
            DescribeUnseen(health)
        ];
        return string.Join(' ', said.Where(line => line is not null));
    }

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
    private static string? DescribeNotOk(HealthReply health)
    {
        var notOk = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Select(part => $"{part.Part.Wire()} ({part.Reason!.Value.Wire()})")
            .ToList();
        if (notOk.Count == 0) return null;

        var parts = new PartsNotOkHoles(string.Join(", ", notOk));
        return MessageText.Format(BenchUserText.PartsNotOk, parts);
    }

    /// <summary>
    /// The parts the Eye can't see now, each with the watching that fails; nothing when it sees them all.
    /// </summary>
    private static string? DescribeUnseen(HealthReply health)
    {
        var unseen = health.Monitoring
            .SelectMany(fault => fault.Parts, (fault, part) => $"{part.Wire()} ({fault.Monitor.Wire()})")
            .ToList();
        if (unseen.Count == 0) return null;

        var parts = new PartsUnseenHoles(string.Join(", ", unseen));
        return MessageText.Format(BenchUserText.PartsUnseen, parts);
    }
}
