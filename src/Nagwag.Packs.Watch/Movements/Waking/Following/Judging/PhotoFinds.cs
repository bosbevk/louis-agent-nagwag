using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>What the person finder found for one question to a model.</summary>
/// <param name="Photo">The newest photo of the question, which the verdict is about.</param>
/// <param name="Finder">What it says of people.</param>
/// <param name="CloseUps">What goes along to be judged one by one.</param>
/// <param name="IsLate">Whether it was still looking when the question had to go out.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PhotoFinds(EyePhoto Photo, SpotterOpinion Finder, IReadOnlyList<CloseUp> CloseUps, bool IsLate)
{
    /// <summary>What was found on the photos before the newest, none standing for one not looked at in time.</summary>
    public IReadOnlyList<StillFinds?> Earlier { get; init; } = [];

    /// <summary>What the finder says once the newest photo was looked at after all.</summary>
    public SpotterOpinion WeighWith(StillFinds newest) => SpotterOpinion.Of([.. Earlier, newest]);
}
