using System.Text.RegularExpressions;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Reading.Doing;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// What the Looking agent itself said in a visit of weapons, ways in that somebody tries, and climbing. Only it sees
/// the photos, so a warning that isn't in here is a guess of the AI that tells the person.
/// </summary>
internal sealed partial class WarningsSaid
{
    private readonly HashSet<string> _weapons;
    private readonly bool _hasATry;
    private readonly bool _hasAClimb;

    /// <summary>What was said until this look.</summary>
    /// <param name="look">The newest look, with what of before the person wasn't told.</param>
    /// <param name="scene">The scene of the visit; none when nobody was woken with one.</param>
    /// <param name="action">What the last photos said somebody did; none when nobody read them.</param>
    /// <param name="answers">What the Looking agent answered to the AI's own questions.</param>
    public WarningsSaid(RoomLook look, Scene? scene, DoingReading? action, IReadOnlyList<string> answers)
    {
        var reading = look.Reading;
        List<string> said =
        [
            .. reading.Persons.SelectMany(person => new[] { person.Does, person.Holds ?? "", person.HoldsAtFirst }),
            reading.Changed, reading.Opinion.What,
            .. look.Untold.Select(step => step.Words),
            .. (scene?.Happened ?? []).Select(one => one.Words),
            .. (action?.Steps ?? []).Select(step => $"{step.Kind.Wire()} {step.What}"),
            action?.Now ?? "",
            .. answers
        ];
        _weapons = [.. said.SelectMany(WarningWords.FindWeapons)];
        List<string> parts = [.. said.SelectMany(ListWhatIs)];
        // A form's "open gate" is what somebody does, and by itself it reads as a gate that is open.
        _hasATry = parts.Exists(part => WarningWords.FindWaysTried(part).Count > 0 ||
                                        WarningWords.FindWaysTried($"to {part}").Count > 0);
        _hasAClimb = parts.Exists(part => WarningWords.FindClimbed(part).Count > 0);
    }

    /// <summary>Whether the Looking agent said every warning in these words, in whatever words of its own.</summary>
    public bool Holds(string words) =>
        WarningWords.FindWeapons(words).All(_weapons.Contains) &&
        (_hasATry || WarningWords.FindWaysTried(words).Count == 0) &&
        (_hasAClimb || WarningWords.FindClimbed(words).Count == 0);

    /// <summary>The sentences that say something is so, and of one with a "not" the parts that have none.</summary>
    private static IEnumerable<string> ListWhatIs(string said) => Sentences.Split(said)
        .SelectMany(one => Denies.IsMatch(one) ? Parts.Split(one).Where(part => !Denies.IsMatch(part)) : [one]);

    /// <summary>Where a sentence ends.</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Sentences { get; }

    /// <summary>Where a part of a sentence ends.</summary>
    [GeneratedRegex(@"[,:]\s*|\s+(?:and|but|while)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Parts { get; }

    /// <summary>"Isn't climbing" and "nobody climbs", and not "climbs".</summary>
    [GeneratedRegex(@"\b(?:no|not|nobody|nothing|none|never|without|cannot|unclear|\w+n['’]t)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Denies { get; }
}
