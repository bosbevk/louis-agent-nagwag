using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;

/// <summary>
/// Takes out of an AI's words that a car stands parked somewhere, that one photo missed it, and that a yard is empty,
/// which is never news. While the program tells of a vehicle that came or went in the look, what is said of one stays.
/// </summary>
internal static partial class ParkedThere
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Vehicle = """
        (?:the|an?|another|one|two|three|some)\s+
        (?:(?!(?:at|by|near|in|on|with|of|to|from|behind|beside|and|or|who|that|the|an?)\b)[a-z-]+\s+){0,3}?
        (?:car|truck|van|vehicle|bakkie|pickup|bus|trailer|motorbike|motorcycle)(?:e?s)?
        """;

    private const string Yard = @"(?:yard|garden|driveway|street|road|parking\s+(?:lot|area)|area)";

    /// <summary>These words without such parts.</summary>
    public static string TakeOut(string words, RoomLook look)
    {
        var left = NothingDone.TakeOut(Empty.Replace(words, ""));
        if (look.Untold.Any(IsNewsOfAVehicle)) return left;

        left = Stands.Replace(left, "");
        // One that the look before missed too may have been taken, and the program doesn't tell that.
        return NothingDone.TakeOut(HasAVehicle(look.Reading) || HasAVehicle(look.Before)
            ? NotSeen.Replace(left, "")
            : left);
    }

    private static bool IsNewsOfAVehicle(RoomStep step) =>
        step is { MustBeTold: true, Of.Other.Kind: OtherKind.Vehicle };

    private static bool HasAVehicle(StoryReading? reading) =>
        reading?.Others.Any(other => other.Kind is OtherKind.Vehicle) is true;

    /// <summary>"A white car is parked on the left", and not "a car is parked with its lights on".</summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}(?:
            {{Vehicle}}\s+(?:(?:is|(?(joint)(?!)|are)){{StandsThere.Often}}\s+(?:parked|standing|stationary)|stands) |
            (?:i{{StandsThere.Often}}(?:\s+can)?\s+see|there\s+(?:is|are)){{StandsThere.Often}}\s+
               (?:{{Vehicle}}\s+(?:that\s+is\s+)?(?:parked|standing)|an?\s+parked\s+(?:car|truck|van|vehicle)))
        {{StandsThere.Where}}{{NothingDone.Ends}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Stands { get; }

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
