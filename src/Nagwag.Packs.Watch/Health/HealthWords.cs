using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Packs.Watch.Messages.HealthTool;
using Nagwag.Packs.Watch.Messages.HealthTool.Holes;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// What the AI hears of how an Eye is: our own sentences and our own names, never a word the Eye wrote. What is broken
/// comes first.
/// </summary>
internal static class HealthWords
{
    /// <summary>What this read of an Eye's health says, or that nobody can say.</summary>
    /// <param name="read">The read.</param>
    /// <param name="isMissing">Whether the settings say the Eye has no such part, which is then left out.</param>
    /// <param name="watch">Whether this program looks by itself now.</param>
    public static string Tell(HealthRead read, Func<DevicePart, bool> isMissing, WatchCondition watch)
    {
        if (read.Health is not { } health) return MessageText.Format(HealthToolMessage.NoAnswer);

        List<string?> lines =
        [
            .. DescribeParts(health, isMissing),
            DescribePretend(health),
            DescribeState(health),
            MessageText.Format(health.PicturesInWatching == SwitchState.On
                ? HealthToolMessage.PhotoSwitchOn
                : HealthToolMessage.PhotoSwitchOff),
            .. DescribeWarmth(health.Warmth),
            MessageText.Format(watch switch
            {
                WatchCondition.On => HealthToolMessage.Watches,
                WatchCondition.Quiet => HealthToolMessage.Quiet,
                _ => HealthToolMessage.DoesNotWatch
            })
        ];
        return string.Join('\n', lines.OfType<string>());
    }

    /// <summary>
    /// A line for the broken parts, one for those working less well, one for those nobody sees now and one for those
    /// that work. A part that isn't there, or that nothing checks at all, is in none of them.
    /// </summary>
    private static IEnumerable<string?> DescribeParts(HealthReply health, Func<DevicePart, bool> isMissing)
    {
        var unseen = health.Monitoring.SelectMany(fault => fault.Parts).Distinct()
            .Where(part => !isMissing(part)).ToList();
        // Its last word on a part it can't see may be an old one, so it is told in that line alone.
        var seen = health.Parts.Where(part => !isMissing(part.Part) && !unseen.Contains(part.Part)).ToList();

        yield return Line(HealthToolMessage.Broken, seen
            .Where(part => part.Condition == PartCondition.Unavailable).Select(NameWithReason));
        yield return Line(HealthToolMessage.WorkingLessWell, seen
            .Where(part => part.Condition == PartCondition.Degraded).Select(NameWithReason));
        yield return Line(HealthToolMessage.NotSeen, unseen.Select(NameOf));
        yield return Line(HealthToolMessage.Working, seen
            .Where(part => part.Condition == PartCondition.Ok).Select(part => NameOf(part.Part)));
    }

    /// <summary>This line with these names in it, or none when there are none.</summary>
    private static string? Line(HealthToolMessage line, IEnumerable<string> names)
    {
        var joined = string.Join(", ", names);
        if (joined.Length == 0) return null;

        var parts = new PartNamesHoles(joined);
        return MessageText.Format(line, parts);
    }

    /// <summary>Which parts are pretend, or that none is.</summary>
    private static string DescribePretend(HealthReply health) =>
        Line(HealthToolMessage.Pretend, health.PretendParts.Select(NameOf))
        ?? MessageText.Format(HealthToolMessage.NonePretend);

    /// <summary>The state the Eye is in.</summary>
    private static string DescribeState(HealthReply health)
    {
        var state = new EyeStateHoles(health.State.Wire());
        return MessageText.Format(HealthToolMessage.State, state);
    }

    /// <summary>
    /// The chip's number with its age and the limits the Eye itself gives for it, and what the heat lets the camera do
    /// where that isn't everything.
    /// </summary>
    private static IEnumerable<string?> DescribeWarmth(WarmthReply warmth)
    {
        // Found by its name: an Eye may tell of more thermometers, in any order.
        var chip = warmth.Temperatures.Single(one => one.Of == Thermometer.PiChip);
        if (chip is { Celsius.Value: { } celsius, ReadAtUtc: { } readAt })
        {
            // Both are cut, never rounded up: 69.9 mustn't read as 70.
            var read = new PiReadHoles((int)Math.Floor(celsius),
                (long)(warmth.AnsweredAtUtc - readAt).TotalSeconds);
            yield return MessageText.Format(HealthToolMessage.PiRead, read);
            yield return DescribeLimits(chip.Limits);
        }
        else
        {
            yield return MessageText.Format(HealthToolMessage.PiUnreadable);
        }

        yield return DescribeCameraHeat(warmth.Camera);
    }

    /// <summary>The Eye's own limits for the chip, or that it gives none.</summary>
    private static string DescribeLimits(LimitsReply? given)
    {
        if (given is not { } limits) return MessageText.Format(HealthToolMessage.NoChipLimits);

        var told = new ChipLimitsHoles(Degrees(limits.WarmFrom), Degrees(limits.StopFrom));
        return MessageText.Format(HealthToolMessage.ChipLimits, told);
    }

    /// <summary>A number of degrees, written the same on every computer.</summary>
    private static string Degrees(double celsius) => celsius.ToString(CultureInfo.InvariantCulture);

    /// <summary>That the heat slows or stops the camera; nothing when it does neither.</summary>
    private static string? DescribeCameraHeat(CameraHeatReply? camera)
    {
        if (camera is not { Reason: { } reason, Stage: not WarmthStage.Normal }) return null;

        var why = new ReasonHoles(WordsFor(reason));
        return MessageText.Format(
            camera.Stage == WarmthStage.Stopped ? HealthToolMessage.CameraStopped : HealthToolMessage.CameraSlowed,
            why);
    }

    /// <summary>A part that isn't as it should be, with why.</summary>
    private static string NameWithReason(PartHealth part)
    {
        // The contract sees to it that a part that isn't ok has a reason.
        var told = new PartWithReasonHoles(NameOf(part.Part), WordsFor(part.Reason!.Value));
        return MessageText.Format(HealthToolMessage.PartWithReason, told);
    }

    /// <summary>Our name for this part.</summary>
    private static string NameOf(DevicePart part) => MessageText.Template(part switch
    {
        DevicePart.CameraModule => HealthPartMessage.Camera,
        DevicePart.FrameStore => HealthPartMessage.PictureStore,
        DevicePart.HeadPosition => HealthPartMessage.Head,
        DevicePart.ServoSupply => HealthPartMessage.MotorPower,
        DevicePart.CoreSupply => HealthPartMessage.BoardPower,
        DevicePart.Radar => HealthPartMessage.Radar,
        // The Eye calls its motion sensor the heat sensor.
        DevicePart.HeatSensor => HealthPartMessage.MotionSensor,
        DevicePart.ThermalSensor => HealthPartMessage.HeatCamera,
        DevicePart.Sonar => HealthPartMessage.Sonar,
        DevicePart.InfraredLights => HealthPartMessage.InfraredLights,
        DevicePart.Microphones => HealthPartMessage.Microphones,
        DevicePart.Speaker => HealthPartMessage.Speaker,
        DevicePart.BoardLink => HealthPartMessage.BoardLink,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, null)
    });

    /// <summary>Our words for this reason.</summary>
    private static string WordsFor(PartReason reason) => MessageText.Template(reason switch
    {
        PartReason.NotCheckedYet => HealthReasonMessage.NotCheckedYet,
        PartReason.NotFitted => HealthReasonMessage.NotFitted,
        PartReason.NotMonitored => HealthReasonMessage.NotMonitored,
        PartReason.NoDriver => HealthReasonMessage.NoDriver,
        PartReason.NoResponse => HealthReasonMessage.NoResponse,
        PartReason.BadReadings => HealthReasonMessage.BadReadings,
        PartReason.PositionLost => HealthReasonMessage.PositionLost,
        PartReason.Overheated => HealthReasonMessage.Overheated,
        PartReason.HeatUnread => HealthReasonMessage.HeatUnread,
        PartReason.CannotClose => HealthReasonMessage.CannotClose,
        PartReason.CameraOffUnseen => HealthReasonMessage.CameraOffUnseen,
        PartReason.InUse => HealthReasonMessage.InUse,
        PartReason.HardwareFault => HealthReasonMessage.HardwareFault,
        PartReason.OverCurrent => HealthReasonMessage.OverCurrent,
        PartReason.ProtectionLockout => HealthReasonMessage.ProtectionLockout,
        PartReason.DriverTimedOut => HealthReasonMessage.DriverTimedOut,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
    });
}
