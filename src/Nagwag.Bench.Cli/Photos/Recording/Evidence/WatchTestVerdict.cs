using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Recording.Evidence;

/// <summary>Who the program says is in the photo, and what the person finder and the model each said.</summary>
/// <param name="Finder">What the person finder says, by its wire word.</param>
/// <param name="Model">What the model says, likewise.</param>
/// <param name="Verdict">What the program makes of both; none when neither could tell.</param>
/// <param name="Maybes">How many more only one of the two saw.</param>
/// <param name="CloseUps">How many close-ups the model was sent.</param>
/// <param name="CloseUpsSeen">What the model says of each.</param>
/// <param name="Somebody">Whether the model sees anybody, where it was asked.</param>
/// <param name="What">Who or what the model says is there, in its own words.</param>
internal sealed record WatchTestVerdict(string Finder, string Model, string? Verdict, int Maybes, int CloseUps,
    IReadOnlyList<string> CloseUpsSeen, string? Somebody, string What)
{
    /// <summary>The evidence for this verdict, the model's words cut to this many runes.</summary>
    public static WatchTestVerdict Of(WatchVerdict verdict, int mostRunes)
    {
        var opinion = verdict.Opinion;
        var what = string.Concat(opinion.What.EnumerateRunes().Take(mostRunes));
        return new WatchTestVerdict(verdict.Finder.Wire(), verdict.Model.Wire(), verdict.Verdict?.Wire(),
            verdict.Maybes, verdict.CloseUps, [.. opinion.CloseUps.Select(seen => seen.Wire())],
            opinion.Somebody?.Wire(), what);
    }
}
