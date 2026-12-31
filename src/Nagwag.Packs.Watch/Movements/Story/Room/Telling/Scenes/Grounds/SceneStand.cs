using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>Where somebody stands in the background, worked out by the program alone.</summary>
/// <param name="On">What their feet are on, in words.</param>
/// <param name="NextTo">What is beside them, in words.</param>
/// <param name="HowFar">How far away they are.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneStand(string On, string NextTo, HowFar HowFar)
{
    /// <summary>Nothing can be told: there is no box, or no background.</summary>
    public static SceneStand NotKnown { get; } = new(MessageText.Format(SceneMessage.NotKnown),
        MessageText.Format(SceneMessage.NotKnown), HowFar.NotKnown);

    /// <summary>The feet are outside the picture, so what they stand on wasn't seen.</summary>
    public static SceneStand NotSeen { get; } = new(MessageText.Format(SceneMessage.NotSeen),
        MessageText.Format(SceneMessage.NotSeen), HowFar.NotKnown);

    /// <summary>The three fields that say it.</summary>
    public IReadOnlyList<SceneField> Tell()
    {
        var far = HowFar switch
        {
            HowFar.FarAway => SceneMessage.FarAway,
            HowFar.Middle => SceneMessage.MiddleDistance,
            HowFar.Close => SceneMessage.Close,
            _ => SceneMessage.NotKnown
        };
        return
        [
            new SceneField(SceneFieldName.StandsOn, On, SceneSource.Program),
            new SceneField(SceneFieldName.NextTo, NextTo, SceneSource.Program),
            new SceneField(SceneFieldName.HowFar, MessageText.Format(far), SceneSource.Program)
        ];
    }
}
