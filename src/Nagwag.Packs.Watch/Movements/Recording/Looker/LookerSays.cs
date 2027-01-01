using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Recording.Looker;

/// <summary>What the Looking agent said is in the photo or the few photos it got, for whoever keeps them.</summary>
/// <param name="People">What it said of people.</param>
/// <param name="SawAnimal">Whether it saw an animal.</param>
/// <param name="SawMovingVehicle">Whether it saw a vehicle do anything but stand there.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record LookerSays(ModelSaid People, bool SawAnimal = false, bool SawMovingVehicle = false)
{
    /// <summary>The words that say a vehicle only stands there.</summary>
    private static readonly string[] Standing = ["parked", "stand", "stationary", "stopped"];

    /// <summary>
    /// What a whole answer in this reading said; none when it holds none, as after a failure. A first quick look only
    /// counts when it saw somebody.
    /// </summary>
    public static LookerSays? Of(WatchPhotoRead read) => read switch
    {
        { Story: { } story } => Of(story),
        { Action.Answer: { } answer } => Of(answer),
        { Count: > 0 } => new LookerSays(ModelSaid.Person),
        _ => null
    };

    /// <summary>Nobody seen where something may have been missed is no answer about people.</summary>
    private static LookerSays Of(StoryReading story)
    {
        var said = ModelOpinion.Of(story).Said;
        return new LookerSays(
            said is ModelSaid.Nobody && story.MayBeMore ? ModelSaid.CannotTell : said,
            story.Others.Any(other => other.IsAnimal) || story.Opinion.CloseUps.Contains(CloseUpSeen.Animal),
            story.Others.Any(IsMovingVehicle));
    }

    private static LookerSays Of(DoingReading answer) => new(
        ModelOpinion.Of(answer).Said,
        answer.Steps.Any(step => step.Who is DoingWho.Animal) ||
        answer.Opinion.CloseUps.Contains(CloseUpSeen.Animal));

    private static bool IsMovingVehicle(StoryOther other) => other.Kind is OtherKind.Vehicle &&
        (other.HasCome || (other.Does.Length > 0 &&
                           !Standing.Any(word => other.Does.Contains(word, StringComparison.OrdinalIgnoreCase))));
}
