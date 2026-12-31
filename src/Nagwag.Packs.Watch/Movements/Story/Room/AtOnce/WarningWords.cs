using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// The words by which the program knows a warning in what a model said of somebody. In doubt they are one, so the
/// person rather hears of a hammer too many.
/// </summary>
internal static class WarningWords
{
    private static readonly string[][] Weapons = StemsOf(
        "knife", "knives", "blade", "dagger", "sword", "machete", "panga", "axe", "hatchet", "gun", "handgun",
        "shotgun", "pistol", "revolver", "rifle", "firearm", "weapon", "baton", "bat", "knobkerrie", "crossbow",
        "crowbar", "cutter", "pry bar", "iron bar", "metal bar", "steel bar", "iron pipe", "metal pipe",
        "steel pipe", "hammer", "sledgehammer", "screwdriver", "wrench", "spanner", "pliers", "grinder", "lock pick");

    private static readonly string[][] Tries = StemsOf(
        "try", "tries", "test", "pull", "push", "tug", "shake", "rattle", "force", "break", "kick", "hit", "bang",
        "smash", "pry", "pries", "open", "handle", "pick lock", "cut lock", "cut padlock", "climb window",
        "crawl window");

    private static readonly string[][] WaysIn = StemsOf(
        "gate", "door", "window", "lock", "padlock", "latch", "garage", "car", "vehicle", "bakkie", "truck", "van");

    private static readonly string[][] Climbs = StemsOf("climb", "clamber", "scale");

    /// <summary>What is climbing only where a wall is named too.</summary>
    private static readonly string[][] Jumps = StemsOf("jump", "vault", "crawl", "pull up");

    private static readonly string[][] Walls = StemsOf("wall", "fence", "gate", "palisade", "railing");

    /// <summary>What anybody may climb, and a window, which is a way in and no wall.</summary>
    private static readonly string[][] Steps = StemsOf(
        "stair", "staircase", "step", "ladder", "tree", "car", "vehicle", "bakkie", "truck", "van", "window");

    /// <summary>Whether these name something that looks like a weapon or a tool to break in with.</summary>
    public static bool NameAWeapon(string words) => Hold(words, Weapons);

    /// <summary>Whether these say that somebody tries to open or move a way in.</summary>
    public static bool SayTheyTry(string words) => Hold(words, Tries) && Hold(words, WaysIn);

    /// <summary>Whether these say that somebody climbs, and not only up the stairs or into a car.</summary>
    public static bool SayTheyClimb(string words) => Hold(words, Walls)
        ? Hold(words, Climbs) || Hold(words, Jumps)
        : Hold(words, Climbs) && !Hold(words, Steps);

    /// <summary>Whether all the words of one of these stand in it.</summary>
    private static bool Hold(string words, string[][] ones)
    {
        var there = ComparedWords.StemsOf(words).ToHashSet();
        return ones.Any(one => one.All(there.Contains));
    }

    private static string[][] StemsOf(params string[] ones) =>
        [.. ones.Select(one => ComparedWords.StemsOf(one).ToArray())];
}
