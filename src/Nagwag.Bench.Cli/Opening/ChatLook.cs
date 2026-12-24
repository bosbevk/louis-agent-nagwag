using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Cli.Looks;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// What the chat opens with: a card that says whose chat it is, and a row for the Eye's camera when its health is
/// known.
/// </summary>
public static class ChatLook
{
    /// <summary>The look of a chat with the Eye this read is of.</summary>
    public static CliLook Of(HealthRead opening) => new()
    {
        Name = MessageText.Format(BenchUserText.ChatName),
        Purpose = MessageText.Format(BenchUserText.ChatPurpose),
        Status = opening.Health is { } health && DescribeCamera(health) is { } camera ? [camera] : []
    };

    /// <summary>
    /// How the Eye's camera is, and whether it is a real one; nothing when the Eye doesn't say or can't see it now.
    /// </summary>
    private static CliStatus? DescribeCamera(HealthReply health)
    {
        // Its last word on a camera it can't see may be an old one, so that is left to the opening line, which says so.
        if (health.Monitoring.Any(fault => fault.Parts.Contains(DevicePart.CameraModule))) return null;
        if (health.Parts.FirstOrDefault(part => part.Part == DevicePart.CameraModule) is not { } camera) return null;

        var isPretend = health.PretendParts.Contains(DevicePart.CameraModule);
        return new CliStatus(MessageText.Format(BenchUserText.CameraRow), camera.Condition.Wire())
        {
            Level = LevelOf(camera.Condition),
            Note = isPretend ? MessageText.Format(BenchUserText.PretendPart) : NoteOf(camera.Condition)
        };
    }

    /// <summary>
    /// What a camera that isn't pretend is called: real, or nothing when none is there or nobody looks at it.
    /// </summary>
    private static string? NoteOf(PartCondition condition) => condition switch
    {
        PartCondition.NotFitted or PartCondition.NotMonitored => null,
        _ => MessageText.Format(BenchUserText.RealPart)
    };

    /// <summary>Whether a part in this condition is good or bad news. One nobody looked at is neither.</summary>
    private static CliStatusLevel LevelOf(PartCondition condition) => condition switch
    {
        PartCondition.Ok => CliStatusLevel.Good,
        PartCondition.Degraded => CliStatusLevel.Warning,
        PartCondition.Unavailable => CliStatusLevel.Bad,
        _ => CliStatusLevel.Neutral
    };
}
