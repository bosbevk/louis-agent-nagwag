using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Cli.Looks;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Finding;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// What the chat opens with: a card that says whose chat it is, a row for the Eye's camera when its health is known,
/// one for the person finder where the watch looks, and one for each of the two agents.
/// </summary>
public static class ChatLook
{
    /// <summary>The look of a chat with the Eye this read is of.</summary>
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="models">The two agents' models.</param>
    /// <param name="picturesGoToTheAi">Whether a photo may go to a model at all.</param>
    /// <param name="finderWorks">Whether the person finder started; none where nobody needs it.</param>
    public static CliLook Of(HealthRead opening, AgentModels models, bool picturesGoToTheAi, bool? finderWorks = null)
    {
        var camera = opening.Health is { } health ? DescribeCamera(health) : null;
        var looks = picturesGoToTheAi && models.Looking.Sight != PictureSight.No;
        return new CliLook
        {
            Name = MessageText.Format(BenchUserText.ChatName),
            Purpose = MessageText.Format(BenchUserText.ChatPurpose),
            Status =
            [
                .. camera is null ? (CliStatus[])[] : [camera],
                .. finderWorks is { } works ? [DescribeFinder(works)] : (CliStatus[])[],
                DescribeAgent(ModelUserText.LookingAgent, models.Looking,
                    looks ? DescribeEffort(models.Looking) : MessageText.Format(ModelUserText.GetsNoPhoto)),
                DescribeAgent(ModelUserText.ManagerAgent, models.Manager, DescribeEffort(models.Manager))
            ]
        };
    }

    /// <summary>Whether RF-DETR can look, in the colours of the camera's row.</summary>
    private static CliStatus DescribeFinder(bool works) =>
        new(MessageText.Format(FinderUserText.Row),
            MessageText.Format(works ? FinderUserText.Ok : FinderUserText.NotOk))
        {
            Level = works ? CliStatusLevel.Good : CliStatusLevel.Bad
        };

    /// <summary>One agent, by the name its setting has, and the model it is on.</summary>
    private static CliStatus DescribeAgent(ModelUserText agent, ChosenModel model, string? note) =>
        new(MessageText.Format(agent), model.Name) { Note = note };

    /// <summary>
    /// How hard this agent thinks, when it is woken first and then in the chat where that is another; nothing when
    /// nobody set it.
    /// </summary>
    private static string? DescribeEffort(ChosenModel model)
    {
        if (model.Effort is not { } effort) return null;

        if (model.WokenEffort is { } woken && woken != effort)
        {
            var two = new TwoEffortsHoles(woken.Wire(), effort.Wire());
            return MessageText.Format(ModelUserText.TwoEfforts, two);
        }

        var written = new AgentEffortHoles(effort.Wire());
        return MessageText.Format(ModelUserText.AgentEffort, written);
    }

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
