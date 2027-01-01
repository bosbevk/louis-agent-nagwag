using System.Text.RegularExpressions;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;

/// <summary>
/// Takes out of an AI's words that a car is gone or can't be seen any more, when that was told or when it was still
/// there a look ago. A car that two looks missed may have been taken, so that stays, once.
/// </summary>
internal static partial class GoneCars
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    /// <summary>"The white car", "vehicle 2" and "the black and white vehicles".</summary>
    private const string Car = $"""
        (?:{ParkedThere.Vehicle} | (?:the\s+)?(?:car|vehicle)\s+\d+ |
           the\s+[a-z]+\s+and\s+(?:the\s+)?[a-z]+\s+(?:car|vehicle)s)
        """;

    private static readonly HashSet<string> Colours =
        [.. Enum.GetValues<ClothingColour>().Except([ClothingColour.CannotTell]).Select(colour => colour.Wire())];

    /// <summary>These words without such parts, unless they are the first to say so of a car that is gone.</summary>
    public static string TakeOut(string words, RoomLook look)
    {
        // The program has that very news in this look, and whoever reads both goes by TakeOutRead.
        if (look.Untold.Any(step => step is
            {
                MustBeTold: true, Kind: StepKind.Left or StepKind.LostSight, Of.Other.Kind: OtherKind.Vehicle
            })) return words;

        var mayBeTaken = !HasAVehicle(look.Reading) && !HasAVehicle(look.Before);
        List<string> told = [.. look.Told.SelectMany(said => Gone.Matches(said)).Select(part => part.Value)];
        var left = Gone.Replace(words, part =>
        {
            if (!mayBeTaken || part.Groups["moved"].Success || told.Exists(one => AreAlike(one, part.Value))) return "";

            told.Add(part.Value);
            return part.Value;
        });
        return left == words ? words : NothingDone.TakeOut(left);
    }

    private static bool HasAVehicle(StoryReading? reading) =>
        reading?.Others.Any(other => other.Kind is OtherKind.Vehicle) is true;

    /// <summary>Whether both may be of the same car: one has no colour, or they share one.</summary>
    private static bool AreAlike(string one, string other)
    {
        var (first, second) = (ListColours(one), ListColours(other));
        return first.Count == 0 || second.Count == 0 || first.Overlaps(second);
    }

    private static HashSet<string> ListColours(string words) =>
        [.. words.ToLowerInvariant().Split([' ', ',', '.'], StringSplitOptions.None).Where(Colours.Contains)];

    /// <summary>These words without such parts, once the person read of this look that a car is gone.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="read">What the person read of the look.</param>
    public static string TakeOutRead(string words, string read) => Gone.IsMatch(read) ? TakeOutAll(words) : words;

    private static string TakeOutAll(string words) =>
        Gone.IsMatch(words) ? NothingDone.TakeOut(Gone.Replace(words, "")) : words;

    /// <summary>
    /// "The white car is gone" and "the car was seen moving and is no longer visible", and not "the man in the car is
    /// gone" or "the car has left through the gate".
    /// </summary>
    [GeneratedRegex($$"""
        {{NothingDone.Begins}}{{Car}}(?:(?:\s*,\s*(?:and\s+)?|\s+and\s+){{Car}})*\s*,?\s+
        (?<moved>(?:is|are|was|were)\s+(?:seen\s+)?(?:moving|driving)\b[^,.;!?]*?\s+and\s+)?
        (?:{{StandsThere.GoneWords}})
        (?:\s+(?:now|any\s*more|any\s+longer))?{{StandsThere.Where}}{{NothingDone.Ends}}
        {{NothingDone.ItMayBeHidden}}{{NothingDone.GoesOn}}
        """, Options)]
    private static partial Regex Gone { get; }
}
