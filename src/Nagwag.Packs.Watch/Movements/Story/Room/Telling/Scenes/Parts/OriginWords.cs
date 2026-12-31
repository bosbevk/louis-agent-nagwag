using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>
/// Takes out what a model says of somebody's skin or origin. The forms ask for neither, but free words can hold them,
/// and a scene never does. It knows the common words alone, so it is a second guard and not the first.
/// </summary>
internal static partial class OriginWords
{
    /// <summary>Words that say it by themselves.</summary>
    private static readonly HashSet<string> Origins = new(StringComparer.OrdinalIgnoreCase)
    {
        "african", "africans", "afrikaner", "american", "arab", "arabic", "asian", "asians", "caucasian", "chinese",
        "complexion", "ethnic", "ethnicity", "european", "foreign", "foreigner", "hispanic", "indian", "indians",
        "latina", "latino", "mixed-race", "nationality", "nigerian", "pakistani", "race", "skin", "skinned", "somali",
        "sotho", "tswana", "xhosa", "zimbabwean", "zulu"
    };

    /// <summary>Words that say it only beside a person or skin: a black jacket and a white dog stay.</summary>
    private static readonly HashSet<string> Shades = new(StringComparer.OrdinalIgnoreCase)
    {
        "black", "brown", "coloured", "colored", "dark", "fair", "light", "pale", "white"
    };

    private static readonly HashSet<string> People = new(StringComparer.OrdinalIgnoreCase)
    {
        "adult", "baby", "boy", "boys", "child", "children", "couple", "female", "females", "girl", "girls", "guard",
        "guards", "guy", "guys", "he", "individual", "individuals", "kid", "kids", "ladies", "lady", "male", "males",
        "man", "men", "people", "person", "persons", "she", "somebody", "someone", "teenager", "teenagers", "woman",
        "women", "youth", "youths"
    };

    /// <summary>Words that may stand between a shade and the person it is said of.</summary>
    private static readonly HashSet<string> Between = new(StringComparer.OrdinalIgnoreCase)
    {
        "adult", "aged", "bald", "bearded", "big", "elderly", "heavy", "large", "little", "middle", "old", "older",
        "security", "short", "slender", "slim", "small", "stocky", "tall", "teenage", "thin", "unknown", "very",
        "young", "younger"
    };

    private static readonly HashSet<string> IsWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "appears", "are", "is", "looks", "seems", "was", "were"
    };

    /// <summary>These words without those. The parts of "dark-skin" and "white/brown" count each by itself.</summary>
    public static IReadOnlyList<string> TakeOut(IReadOnlyList<string> words)
    {
        List<(string Text, bool GoesOn)> all =
        [
            .. words.Select(word => Joint.Split(word)).SelectMany(parts =>
                parts.Select((part, at) => (part, at < parts.Length - 1)))
        ];
        var bare = all.Select(part => part.Text.Trim(',', '(', ')', '"', '\'', '!', '?', '-', '/')).ToList();
        var isTaken = new bool[all.Count];

        // From the end, so that of "light brown man" first "brown" goes and then "light", which now stands before him.
        for (var at = all.Count - 1; at >= 0; at--)
        {
            isTaken[at] |= Origins.Contains(bare[at]) || (Shades.Contains(bare[at]) && IsOfSomebody(at));
            if (!isTaken[at]) continue;

            if (FindIs(at) is { } verb) isTaken[verb] = true;
            if (at > 0 && bare[at - 1] == "very") isTaken[at - 1] = true;
        }

        var kept = new List<string>();
        var isOpen = false;
        for (var at = 0; at < all.Count; at++)
        {
            if (isTaken[at])
            {
                // What was joined to it stands by itself now.
                if (isOpen) kept[^1] = kept[^1].TrimEnd('-', '/');
                isOpen = false;
                continue;
            }

            if (isOpen) kept[^1] += all[at].Text;
            else kept.Add(all[at].Text);
            isOpen = all[at].GoesOn;
        }

        return kept;

        // Said of the person or the skin that comes next, or of the one before "is". Somebody "in black" wears it.
        bool IsOfSomebody(int at)
        {
            if (FindIs(at) is not null) return true;
            if (at > 0 && bare[at - 1].Equals("in", StringComparison.OrdinalIgnoreCase)) return false;

            var next = at + 1;
            while (next < all.Count && (Between.Contains(bare[next]) || isTaken[next])) next++;
            return isTaken.ElementAtOrDefault(at + 1) || People.Contains(bare.ElementAtOrDefault(next) ?? "");
        }

        // The "is" of "the man is black", with nothing but shades and such words between.
        int? FindIs(int at)
        {
            var before = at - 1;
            while (before > 0 && (Shades.Contains(bare[before]) || Between.Contains(bare[before]))) before--;
            return before > 0 && IsWords.Contains(bare[before]) &&
                   (People.Contains(bare[before - 1]) || Origins.Contains(bare[before - 1]))
                ? before
                : null;
        }
    }

    /// <summary>Right after a dash or a slash inside a word.</summary>
    [GeneratedRegex(@"(?<=\w[-/])(?=\w)")]
    private static partial Regex Joint { get; }
}
