using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>What the spotter says of people on all the stills of one question.</summary>
/// <param name="Said">What it comes to.</param>
/// <param name="People">The most people it is sure of on one still.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SpotterOpinion(SpotterSaid Said, int People)
{
    /// <summary>One that says nothing, since nobody looked.</summary>
    public static SpotterOpinion NotLooked { get; } = new(SpotterSaid.NotLooked, 0);

    /// <summary>On how many of the stills it saw something too faint or too cut off for a box.</summary>
    public int TooFaint { get; init; }

    /// <summary>
    /// The opinion on these stills, none standing for one that wasn't looked at in time. One still that wasn't looked
    /// at leaves open whether somebody is there.
    /// </summary>
    public static SpotterOpinion Of(params IReadOnlyList<StillFinds?> stills)
    {
        var most = stills.OfType<StillFinds>().Select(still => still.Boxes.Count(IsSurelyAPerson))
            .DefaultIfEmpty().Max();
        return new SpotterOpinion(WhatIsSaid(stills, most), most)
        {
            TooFaint = stills.Count(still => still is { Answer: Spotted { CallsForALook: true } })
        };
    }

    /// <summary>What these stills come to, with this many people it is sure of.</summary>
    private static SpotterSaid WhatIsSaid(IReadOnlyList<StillFinds?> stills, int surePeople)
    {
        if (surePeople > 0) return SpotterSaid.Person;
        if (stills.OfType<StillFinds>().Any(still => still.Boxes.Any(box => box.Kind is SpottedKind.Person)))
            return SpotterSaid.PersonOrAnimal;

        var isAllSeen = stills.Count > 0 && stills.All(still => still is { HasLooked: true });
        return isAllSeen ? SpotterSaid.None : SpotterSaid.NotLooked;
    }

    private static bool IsSurelyAPerson(SpottedBox box) => box is { Kind: SpottedKind.Person, MayBeAnimal: false };
}
