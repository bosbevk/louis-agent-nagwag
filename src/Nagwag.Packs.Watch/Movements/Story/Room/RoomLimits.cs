using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>How much of a visit is remembered, so one of many hours grows no larger than a short one.</summary>
/// <param name="Members">The most people, animals and things. Whoever left longest ago goes first.</param>
/// <param name="Steps">The most steps of each. Their first is always kept, and then the newest.</param>
/// <param name="Untold">The most steps that wait to be told. One that has to be told goes last.</param>
/// <param name="Told">The most of what the person was told.</param>
/// <param name="StoryLetters">The most letters of the story in words, four of them being about a token.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record RoomLimits(int Members, int Steps, int Untold, int Told, int StoryLetters)
{
    /// <summary>The limits a program runs with.</summary>
    public static RoomLimits Default { get; } =
        new(Members: 30, Steps: 12, Untold: 40, Told: 5, StoryLetters: 1600);

    /// <summary>
    /// How long after a step was news the very same one of the same person is news again. None: it always is.
    /// </summary>
    public TimeSpan SameStepAgainAfter { get; init; } = TimeSpan.Zero;

    /// <summary>What the person is warned of at once.</summary>
    public AtOnceList AtOnce { get; init; } = AtOnceList.Default;
}
