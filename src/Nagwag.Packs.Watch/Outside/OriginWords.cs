using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Outside;

/// <summary>
/// Takes out what a model says of somebody's skin or origin. The forms ask for neither, but free words can hold them,
/// and nothing that is shown, told or kept does. It knows the common words alone, so it is a second guard and
/// not the first.
/// </summary>
internal static partial class OriginWords
{
    /// <summary>Words that say it by themselves.</summary>
    private static readonly HashSet<string> Origins = new(StringComparer.OrdinalIgnoreCase)
    {
        "african", "africans", "afrikaner", "afrikaners", "amaxhosa", "amazulu", "american", "americans", "angolan",
        "angolans", "arab", "arabic", "arabs", "asian", "asians", "bapedi", "basotho", "batswana", "botswanan",
        "bushman", "bushmen", "caucasian", "chinese", "complexion", "congolese", "ethiopian", "ethnic", "ethnicities",
        "ethnicity", "european", "europeans", "foreign", "foreigner", "foreigners", "griqua", "herero", "hispanic",
        "hispanics", "indian", "indians", "kenyan", "khoikhoi", "khoisan", "latina", "latino", "latinos", "lemba",
        "malagasy", "malawian", "malawians", "mauritian", "mixed-race", "mosotho", "motswana", "mozambican",
        "mozambicans", "namibian", "namibians", "nationalities", "nationality", "ndebele", "nigerian", "nigerians",
        "ovambo", "pakistani", "pakistanis", "pedi", "race", "races", "racial", "sepedi", "sesotho", "setswana",
        "shangaan", "shona", "skin", "skinned", "somali", "somalis", "sotho", "swati", "swazi", "swazis", "tanzanian",
        "tribal", "tribe", "tsonga", "tswana", "ugandan", "venda", "vhavenda", "xhosa", "xhosas", "zambian", "zambians",
        "zimbabwean", "zimbabweans", "zulu", "zulus"
    };

    /// <summary>Words that say it only beside a person or skin: a black jacket and a white dog stay.</summary>
    private static readonly HashSet<string> Shades = new(StringComparer.OrdinalIgnoreCase)
    {
        "black", "brown", "coloured", "colored", "dark", "fair", "light", "pale", "white"
    };

    private static readonly HashSet<string> People = new(StringComparer.OrdinalIgnoreCase)
    {
        "adult", "baby", "boy", "boys", "child", "children", "couple", "female", "females", "girl", "girls", "guard",
        "guards", "guy", "guys", "individual", "individuals", "kid", "kids", "ladies", "lady", "male", "males", "man",
        "men", "people", "person", "persons", "somebody", "someone", "teenager", "teenagers", "woman", "women", "youth",
        "youths"
    };

    /// <summary>Words for a person that no shade stands before: "in the dark he waits" says nothing of him.</summary>
    private static readonly HashSet<string> Pronouns = new(StringComparer.OrdinalIgnoreCase) { "he", "she", "they" };

    /// <summary>Words that may stand between a shade and the person it is said of.</summary>
    private static readonly HashSet<string> Between = new(StringComparer.OrdinalIgnoreCase)
    {
        "adult", "aged", "bald", "bearded", "big", "elderly", "heavy", "large", "little", "middle", "old", "older",
        "security", "short", "slender", "slim", "small", "stocky", "tall", "teenage", "thin", "unknown", "very",
        "young", "younger"
    };

    /// <summary>Words that say nothing of a person when they stand alone with the one they name.</summary>
    private static readonly HashSet<string> Empty = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "one", "that", "the", "this"
    };

    private static readonly HashSet<string> IsWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "appears", "are", "is", "looks", "seems", "was", "were"
    };

    /// <summary>
    /// A text without those words, and as it was when it holds none of them. A sentence that said nothing else, such as
    /// "The man is African.", goes whole.
    /// </summary>
    public static string TakeOut(string text) => string.Join('\n', text.Split('\n').Select(TakeOutOfLine));

    private static string TakeOutOfLine(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // A joined word may lose a part and still be one word, so the words are held against each other.
        if (TakeOut(words).SequenceEqual(words)) return line;

        var left = new List<string>();
        for (var from = 0; from < words.Length;)
        {
            var end = Array.FindIndex(words, from, EndsSentence);
            var until = end < 0 ? words.Length : end + 1;
            var sentence = words[from..until];
            var kept = TakeOut(sentence);
            if (!SaidNothingElse(sentence, kept)) left.AddRange(kept);
            from = until;
        }

        return string.Join(' ', left);
    }

    /// <summary>Whether a sentence said only what somebody is, and now names them and no more.</summary>
    private static bool SaidNothingElse(string[] sentence, IReadOnlyList<string> kept) =>
        kept.Count(IsVerb) < sentence.Count(IsVerb) &&
        kept.Select(Bare).All(word => Empty.Contains(word) || NamesSomebody(word));

    private static bool NamesSomebody(string word) => People.Contains(word) || Pronouns.Contains(word);

    private static bool IsVerb(string word) => IsWords.Contains(Bare(word));

    /// <summary>These words without those. The parts of "dark-skin" and "white/brown" count each by itself.</summary>
    public static IReadOnlyList<string> TakeOut(IReadOnlyList<string> words)
    {
        List<(string Text, bool GoesOn)> all =
        [
            .. words.Select(word => Joint.Split(word)).SelectMany(parts =>
                parts.Select((part, at) => (part, at < parts.Length - 1)))
        ];
        var bare = all.Select(part => Bare(part.Text)).ToList();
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
                // The sentence still ends there.
                if (kept.Count > 0 && EndsSentence(all[at].Text) && !EndsSentence(kept[^1]))
                    kept[^1] = kept[^1].TrimEnd(',') + all[at].Text[^1];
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

            // Whoever the next sentence begins with isn't who this is said of.
            if (EndsSentence(all[at].Text)) return false;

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
                   (NamesSomebody(bare[before - 1]) || Origins.Contains(bare[before - 1]))
                ? before
                : null;
        }
    }

    /// <summary>The word without the marks around it, and "man" for "man's".</summary>
    private static string Bare(string word)
    {
        var bare = word.Trim(',', '.', ';', ':', '(', ')', '"', '\'', '!', '?', '-', '/');
        return bare.EndsWith("'s", StringComparison.Ordinal) || bare.EndsWith("\u2019s", StringComparison.Ordinal)
            ? bare[..^2]
            : bare;
    }

    private static bool EndsSentence(string word) => word.LastOrDefault() is '.' or '!' or '?' or ';';

    /// <summary>Right after a dash or a slash inside a word.</summary>
    [GeneratedRegex(@"(?<=\w[-/])(?=\w)")]
    private static partial Regex Joint { get; }
}
