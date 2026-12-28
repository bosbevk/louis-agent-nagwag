using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// All there is to say of which Eye the chat is with: what is wrong with it, what is pretend, its state, what it
/// hasn't got and whether its photo switch is on. The log gets it whole, and the chat's first lines take from it. Only
/// our own words and the contract's are ever in it, never a text the Eye wrote.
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
                DescribeWrong(health, parts), DescribePretend(health), DescribeMissing(parts),
                DescribeMotors(opening.HasNoMotors), DescribePhotos(health)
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

    /// <summary>What a person calls this part of the Eye's health.</summary>
    private static string NameOf(DevicePart part) => part switch
    {
        DevicePart.CameraModule => MessageText.Template(PartUserText.Camera),
        DevicePart.FrameStore => MessageText.Template(PartUserText.PictureStore),
        DevicePart.HeadPosition => MessageText.Template(PartUserText.Head),
        DevicePart.ServoSupply => MessageText.Template(PartUserText.MotorPower),
        DevicePart.CoreSupply => MessageText.Template(PartUserText.BoardPower),
        DevicePart.Radar => NameOf(EyePart.Radar),
        // The Eye calls its motion sensor the heat sensor.
        DevicePart.HeatSensor => NameOf(EyePart.MotionSensor),
        DevicePart.ThermalSensor => NameOf(EyePart.HeatCamera),
        DevicePart.Sonar => MessageText.Template(PartUserText.Sonar),
        DevicePart.InfraredLights => MessageText.Template(PartUserText.InfraredLights),
        DevicePart.Microphones => MessageText.Template(PartUserText.Microphones),
        DevicePart.Speaker => NameOf(EyePart.Speaker),
        DevicePart.BoardLink => MessageText.Template(PartUserText.BoardLink),
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, null)
    };

    /// <summary>That the Eye can't turn, since it has no motors; nothing when it has.</summary>
    private static string? DescribeMotors(bool hasNoMotors) =>
        hasNoMotors ? MessageText.Format(BenchUserText.NoMotors) : null;

    /// <summary>That nobody can say which answers are real, with the kind of failure that is due to.</summary>
    private static string DescribeUnread(string failure)
    {
        var unread = new PretendPartsUnreadHoles(failure);
        return MessageText.Format(BenchUserText.PretendPartsUnread, unread);
    }

    /// <summary>The line that names every pretend part.</summary>
    internal static string DescribeParts(HealthReply health)
    {
        var pretend = new PretendNamesHoles(string.Join(", ", health.PretendParts.Select(NameOf)));
        return MessageText.Format(BenchUserText.PretendNames, pretend);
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

        var pretend = new PretendPartsHoles(string.Join(", ", health.PretendParts.Select(NameOf)), state);
        return MessageText.Format(BenchUserText.PretendParts, pretend);
    }

    /// <summary>
    /// That the Eye takes a photo while it watches too, when its switch for that is on; nothing in any other case.
    /// </summary>
    private static string? DescribePhotos(HealthReply health) =>
        health.PicturesInWatching == SwitchState.On ? MessageText.Template(BenchUserText.PhotosWhileWatching) : null;

    /// <summary>
    /// Every real part that is worse than it should be, or that the Eye can't see now, each named once; nothing when
    /// there is none. A pretend part has nothing real to be wrong.
    /// </summary>
    internal static string? DescribeWrong(HealthReply health, EyeParts parts)
    {
        var wrong = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Select(part => part.Part)
            .Union(health.Monitoring.SelectMany(fault => fault.Parts))
            .Where(part => !parts.Lacks(part) && !health.PretendParts.Contains(part))
            .Select(NameOf)
            .ToList();
        if (wrong.Count == 0) return null;

        var named = new PartsNotOkHoles(string.Join(", ", wrong));
        return MessageText.Format(BenchUserText.PartsNotOk, named);
    }
}
