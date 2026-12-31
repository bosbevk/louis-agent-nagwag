using LouisAgent.Abstractions.Packs;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch;

/// <summary>The pack's toolsets as an agent reads of them: what each is for, its guide and its tools.</summary>
internal static class WatchToolsets
{
    /// <summary>The guide that tells an agent its Eye can't turn.</summary>
    private const string CantTurnGuide = "eye-that-cant-turn";

    /// <summary>The guide that tells an agent it is the watchman who told what stands in the chat.</summary>
    private const string ToldGuide = "told-photos";

    /// <summary>The same guide where it can't look by itself, such as when no picture may go to a model.</summary>
    private const string ToldGuideWithNoWatch = "told-photos-no-watch";

    /// <summary>The one that takes a photo and shows it.</summary>
    /// <param name="make">Makes its tool.</param>
    /// <param name="hasNoMotors">Whether the Eye can't turn.</param>
    public static PackToolset Photos(Func<PhotoTools> make, bool hasNoMotors) =>
        Of(WatchPack.Photos, "Takes a photo with the Eye and shows it to the person", () => [make()],
            [typeof(PhotoTools)], hasNoMotors ? CantTurnGuide : null);

    /// <summary>The one that says what the camera sees.</summary>
    public static PackToolset View(Func<ViewTools> make) =>
        Of(WatchPack.View, "Takes a photo with the Eye, shows it to the person and says what it shows",
            () => [make()], [typeof(ViewTools)]);

    /// <summary>The one that says how the Eye is.</summary>
    public static PackToolset Health(Func<HealthTools> make) =>
        Of(WatchPack.Health, "Says how the Eye is", () => [make()], [typeof(HealthTools)]);

    /// <summary>The one for what the watchman told; empty where nothing is ever woken.</summary>
    /// <param name="make">Makes its tools.</param>
    /// <param name="wakes">Whether the AI is ever woken.</param>
    /// <param name="watches">Whether the program can look by itself.</param>
    public static PackToolset Told(Func<IReadOnlyList<object>> make, bool wakes, bool watches)
    {
        var guide = watches ? ToldGuide : ToldGuideWithNoWatch;
        return Of(WatchPack.Told, "Opens, or reads again, the photo of something the watchman told the person",
            wakes ? make : () => [], wakes ? [typeof(ToldPhotoTools), typeof(AskToldPhotoTools)] : [],
            wakes ? guide : null);
    }

    /// <summary>The one a turn the AI was woken for ends with.</summary>
    public static PackToolset Ending(AwakeTurn turn) =>
        Of(WatchPack.Ending, "Ends a turn the AI was woken for", () => [new EndingTools(turn)],
            [typeof(EndingTools)]);

    /// <summary>The one such a turn looks with.</summary>
    public static PackToolset Looking(Func<IReadOnlyList<object>> make) =>
        Of(WatchPack.Looking, "Takes a photo nobody asked for and says what it shows", make,
            [typeof(LookTools), typeof(LookCloserTools)]);

    private static PackToolset Of(string name, string description, Func<IReadOnlyList<object>> make,
        IReadOnlyList<Type> types, string? guide = null) =>
        new(name, description, guide, MissingSettings: _ => [], CreateTools: _ => make(), ToolTypes: types);
}
