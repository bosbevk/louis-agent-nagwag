using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>What the program made of who is in a still, for a person who tests it. The watch tells nobody.</summary>
/// <param name="Finder">What the person finder says.</param>
/// <param name="Model">What the model says.</param>
/// <param name="Verdict">What the program makes of both; none when neither can say anything.</param>
/// <param name="Maybes">How many more only one of the two saw.</param>
/// <param name="Opinion">What the model said beside its count. Its words are text from outside.</param>
/// <param name="CloseUps">How many close-ups the model was sent.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WatchVerdict(SpotterSaid Finder, ModelSaid Model, PersonVerdict? Verdict, int Maybes,
    SecondOpinion Opinion, int CloseUps)
{
    /// <summary>On how many of the photos the finder saw something too faint or cut off for a box.</summary>
    public int TooFaint { get; init; }
}
