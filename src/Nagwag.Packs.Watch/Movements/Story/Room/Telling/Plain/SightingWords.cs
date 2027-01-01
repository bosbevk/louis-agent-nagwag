using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>How somebody or something was, as it stands in a sentence after "is".</summary>
internal static class SightingWords
{
    /// <summary>Colours the form has no word for, so a silver car isn't called a grey silver one.</summary>
    private static readonly string[] Metals = ["silver", "gold"];

    /// <summary>How a model or the program says that it can't make out a thing.</summary>
    private static readonly string[] Unclear = ["n't clear", "not clear", "unclear"];

    /// <summary>
    /// What a person does and where, such as "walking along the road, in the middle" or "standing in the middle";
    /// "there" when nothing is known.
    /// </summary>
    public static string Tell(Sighting seen)
    {
        var doing = TellDoing(seen);
        if (LeaveOutUnclear(seen.Holds ?? "") is { Length: > 0 } holds)
            doing = Fill(PlainMessage.With, doing.Length == 0 ? Text(PlainMessage.There) : doing, AddArticle(holds));
        if (doing.Length > 0 || !seen.IsPartTold) return AddSpot(doing, seen.Spot);

        // A warning says all that they do, so only that they are there is left: "there, on the left".
        var (there, where) = (Text(PlainMessage.There), StateWords.TellSpot(seen.Spot));
        return where.Length == 0 ? there : $"{there}, {where}";
    }

    /// <summary>What an animal or a vehicle does and where, a parked one by its place in the picture.</summary>
    public static string TellOther(Sighting seen)
    {
        var doing = DoingWords.Mend(seen.Does);
        return DoingWords.IsParked(seen.Does) && StateWords.TellSpot(seen.Spot) is { Length: > 0 } spot
            ? Fill(PlainMessage.Parked, spot)
            : AddSpot(doing, seen.Spot);
    }

    /// <summary>An animal or a thing seen for the first time: "a blue van", or "another cat".</summary>
    public static string NameNew(MemberName name, StoryOther other)
    {
        var colour = other.Colour is ClothingColour.CannotTell or ClothingColour.Mixed ? "" : other.Colour.Wire();
        var isNamed = name.What.Split(' ').Any(word => word == colour || Metals.Contains(word));
        var what = colour.Length == 0 || isNamed ? name.What : $"{colour} {name.What}";
        return name.IsLikeAnother ? Fill(PlainMessage.Another, what) : AddArticle(what);
    }

    /// <summary>The same with "a" or "an" before it, unless it needs none.</summary>
    public static string AddArticle(string what)
    {
        var words = what.Trim().TrimEnd('.');
        var first = words.Split(' ')[0].ToLowerInvariant();
        var isCounted = first is "a" or "an" or "the" or "two" or "three" or "some" or "his" or "her" or "their" ||
                        char.IsDigit(first.FirstOrDefault());
        // More than one takes no article, and a glass does.
        var isSeveral = words.EndsWith('s') && !words.EndsWith("ss", StringComparison.Ordinal);
        if (first.Length == 0 || isCounted || isSeveral) return words;

        return Fill("aeiou".Contains(first[0], StringComparison.Ordinal) ? PlainMessage.An : PlainMessage.A, words);
    }

    /// <summary>What they hold, without the things of which it is only said that they aren't clear.</summary>
    private static string LeaveOutUnclear(string holds)
    {
        var things = holds.Split(", ", StringSplitOptions.RemoveEmptyEntries);
        return string.Join(", ", things.Where(thing => !Unclear.Any(words =>
            thing.Contains(words, StringComparison.OrdinalIgnoreCase))));
    }

    /// <summary>How they hold themselves too, where that says more than what they do.</summary>
    private static string TellDoing(Sighting seen)
    {
        var (posture, doing) = (seen.Posture.Tell(), DoingWords.Mend(seen.Does));
        if (doing.Length == 0 || posture.Length == 0) return $"{posture}{doing}";

        var isPlain = seen.Posture is PersonPosture.Standing or PersonPosture.Walking or PersonPosture.Leaving;
        return isPlain || ComparedWords.ShareOne(posture, doing) ? doing : Fill(PlainMessage.And, posture, doing);
    }

    private static string AddSpot(string doing, StorySpot spot)
    {
        var where = StateWords.TellSpot(spot);
        if (doing.Length == 0) return where.Length == 0 ? Text(PlainMessage.There) : where;
        if (where.Length == 0 || ComparedWords.ShareOne(where, doing)) return doing;

        return doing.Contains(' ') ? $"{doing}, {where}" : $"{doing} {where}";
    }

    /// <summary>A piece of a sentence with nothing to fill in.</summary>
    public static string Text(PlainMessage message) => MessageText.Format(message);

    /// <summary>A piece of a sentence round these words.</summary>
    public static string Fill(PlainMessage message, string words)
    {
        var holes = new WordsHoles(words);
        return MessageText.Format(message, holes);
    }

    /// <summary>The same with words before and after.</summary>
    public static string Fill(PlainMessage message, string before, string words)
    {
        var holes = new WithHoles(before, words);
        return MessageText.Format(message, holes);
    }
}
