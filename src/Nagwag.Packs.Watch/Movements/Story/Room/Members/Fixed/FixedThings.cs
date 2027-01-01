using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;

/// <summary>
/// What belongs to the place itself, such as a fence or a gate. It stays in the scene, and that it stands there is news
/// to nobody.
/// </summary>
internal static class FixedThings
{
    private static readonly HashSet<string> Names =
    [
        .. ComparedWords.StemsOf("""
            fence gate wall hedge door window palisade railing path pavement road street driveway tree bush pole post
            house building garage roof
            """)
    ];

    /// <summary>The words that say that such a thing isn't as it was.</summary>
    private static readonly HashSet<string> Changed =
    [
        .. """
            open opens opened opening ajar unlocked unlatched closes closing broken breaks damaged bent smashed moved
            moves moving displaced missing fallen falls falling swings swinging slides sliding burns burning
            """.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries)
    ];

    /// <summary>Whether a step says no more of such a thing than that it is there, or isn't seen now.</summary>
    /// <param name="thing">What the step is about; none for a person.</param>
    /// <param name="words">What the step says of it.</param>
    public static bool OnlyStand(StoryOther? thing, string words) =>
        thing is { Kind: OtherKind.Thing } && ComparedWords.StemsOf(thing.Name).LastOrDefault() is { } name &&
        Names.Contains(name) &&
        !words.ToLowerInvariant().Split([' ', ',', '.', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Any(Changed.Contains);
}
