using System.Text.RegularExpressions;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;

/// <summary>
/// Takes out of an AI's words that a car stands parked somewhere, that one photo missed it, that it moved where no box
/// shows that, and that a yard is empty, which is never news. While the program tells of a vehicle that
/// came or went in the look, what is said of one stays.
/// </summary>
internal static partial class ParkedThere
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    internal const string Vehicle = """
        (?:the|an?|another|one|two|three|some)\s+
        (?:(?!(?:at|by|near|in|on|with|of|to|from|behind|beside|and|or|who|that|the|an?)\b)[a-z-]+\s+){0,3}?
        (?:car|sedan|hatchback|suv|truck|van|vehicle|bakkie|pickup|bus|trailer|motorbike|motorcycle)(?:e?s)?
        """;

    private const string Yard = @"(?:yard|garden|driveway|street|road|parking\s+(?:lot|area)|area)";

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words, RoomLook look)
    {
        var left = NothingDone.TakeOut(Empty.Replace(words, ""));
        // A car whose boxes show that it drives isn't parked, whatever the AI makes of it.
        if (look.Untold.Any(step => IsNewsOfAVehicle(step) && step.Kind is StepKind.Went))
            return NothingDone.TakeOut(Stands.Replace(left, ""));
        if (look.Untold.Any(IsNewsOfAVehicle)) return left;

        left = Stands.Replace(HasMoved(look) ? left : Moves.Replace(left, ""), "");
        // One that the look before missed too may have been taken, and the program doesn't tell that.
        return NothingDone.TakeOut(HasAVehicle(look.Reading) || HasAVehicle(look.Before)
            ? NotSeen.Replace(left, "")
            : left);
    }

    /// <summary>These words without that a car stands parked, once the program told of one in the same look.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="read">What the person read of the look.</param>
    public static string TakeOutRead(string words, string read) =>
        Told.IsMatch(read) ? NothingDone.TakeOut(Stands.Replace(words, "")) : words;

    /// <summary>Whether these words tell of a vehicle more than that it isn't seen now.</summary>
    internal static bool TellsOfOne(string words) => Told.IsMatch(NotSeen.Replace(words, ""));

    /// <summary>
    /// Whether one is on the move, or stands where none stood a look ago by the places themselves. In which part of the
    /// photo a model puts one is no proof, since it says another part of the same car now and then.
    /// </summary>
    private static bool HasMoved(RoomLook look)
    {
        List<ViewArea> stood = [.. ListPlaces(look.Before)];
        return look.Reading.Others.Any(one => one.Kind is OtherKind.Vehicle && DoingWords.IsOnTheMove(one.Does)) ||
               (stood.Count > 0 && ListPlaces(look.Reading).Any(now =>
                   !stood.Exists(then => Overlap.AreAlike(now, then))));
    }

    private static IEnumerable<ViewArea> ListPlaces(StoryReading? reading) => (reading?.Others ?? [])
        .Where(other => other.Kind is OtherKind.Vehicle).Select(other => other.Area).OfType<ViewArea>();

    private static bool IsNewsOfAVehicle(RoomStep step) =>
        step is { MustBeTold: true, Of.Other.Kind: OtherKind.Vehicle };

    private static bool HasAVehicle(StoryReading? reading) =>
        reading?.Others.Any(other => other.Kind is OtherKind.Vehicle) is true;

    /// <summary>"A white car is parked on the left", and not "a car is parked with its lights on".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            {{Vehicle}}\s+(?:(?:is|remains|stays|(?(joint)(?!)|are)){{StandsThere.Often}}\s+
               (?:parked|standing|stationary)|stands) |
            (?:i{{StandsThere.Often}}(?:\s+can)?\s+see|there\s+(?:is|are)){{StandsThere.Often}}\s+
               (?:{{Vehicle}}\s+(?:that\s+is\s+)?(?:parked|standing)|an?\s+parked\s+(?:car|truck|van|vehicle)))
        {{StandsThere.Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Stands { get; }

    /// <summary>"The dark car was seen moving to the right", and not "the man moved the car".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}{{Vehicle}}\s+
        (?:(?:is|are|was|were|has|have|seems?\s+to|appears?\s+to){{StandsThere.Often}}\s+)?
        (?:(?:been\s+)?(?:seen\s+)?(?:to\s+)?(?:have\s+)?)(?:move[sd]?|moving|shifted)\b[^,.;!?]*?
        {{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Moves { get; }

    /// <summary>A line of the program's about a car.</summary>
    [GeneratedRegex($$"""\b{{Vehicle}}\b""", Options)]
    private static partial Regex Told { get; }

    /// <summary>"The white car is not visible now", and not "the white car has left".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            i\s+(?:do\s+not|don['’]t|can\s*not|can['’]t|can\s+no\s+longer|no\s+longer)\s+see\s+{{Vehicle}} |
            {{Vehicle}}\s+(?:(?:is|are)(?:\s+not|n['’]t|\s+no\s+longer){{StandsThere.Often}}\s+
                  (?:visible|seen|in\s+view) |
               (?:cannot|can\s+not|can['’]t|can\s+no\s+longer)\s+be\s+seen))
        (?:\s+any\s*more|\s+any\s+longer)?{{StandsThere.Where}}{{NothingDone.Ends}}
        {{NothingDone.ItMayBeHidden}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex NotSeen { get; }

    /// <summary>"The yard is empty" and "I see an empty yard", and not "the yard is empty but for a bag".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            (?:the|an?)\s+{{Yard}}\s+(?:is|looks|seems|stays|appears){{StandsThere.Often}}\s+(?:to\s+be\s+)?
               (?:empty|deserted) |
            (?:i{{StandsThere.Often}}(?:\s+can)?\s+see|there\s+is|it\s+is|it['’]s){{StandsThere.Often}}\s+
               (?:the|an?)\s+(?:empty|deserted)\s+{{Yard}} |
            (?:the|an?)\s+(?:empty|deserted)\s+{{Yard}}\s+is\s+(?:visible|seen|there))
        {{StandsThere.Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Empty { get; }
}
