using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Placing;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Bench.Cli.Telling.Names;

/// <summary>
/// Calls a man, a woman or a child by what they wear, as a neighbour would: "the woman in the blue dress". Their
/// number is the program's own, which it goes by everywhere else, and the person never reads it.
/// </summary>
internal static partial class WornNames
{
    /// <summary>What may stand between a name and the same clothes told once more.</summary>
    private static readonly HashSet<string> Joining = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "dressed", "in", "like", "looks", "the", "wearing", "who", "with"
    };

    private const string Like = "like ", Again = " again";

    private static readonly string[] Articles = ["the", "a", "an"];

    /// <summary>These words with nobody in them called by a number.</summary>
    /// <param name="words">What the AI or the program wrote.</param>
    /// <param name="people">Those it is about, with what they wear.</param>
    public static string Tell(string words, IReadOnlyList<SeenPerson> people)
    {
        words = TwiceNamed.Mend(words, number => FindClothes(people, number));
        var told = new StringBuilder();
        var called = new Dictionary<string, string>();
        var done = 0;
        foreach (Match name in Names.Matches(words))
        {
            told.Append(words, done, name.Index - done);
            done = name.Index + name.Length;
            var (word, number) = (name.Groups["word"].Value.ToLowerInvariant(), name.Groups["number"].Value);
            var clothes = FindClothes(people, number);
            var isAgain = called.ContainsKey(number);
            if (told.ToString().EndsWith(Like, StringComparison.OrdinalIgnoreCase) && (isAgain || clothes.Length == 0))
            {
                // Told of already, so that they look like themselves would say nothing.
                told.Append(MessageText.Format(PlacingText.SomebodyOfBefore));
                if (words.AsSpan(done).StartsWith(Again, StringComparison.Ordinal)) done += Again.Length;
                continue;
            }

            var isOnlyOne = !called.Any(one => one.Key != number && one.Value.Split(' ')[0] == word);
            if (!isAgain) called[number] = Describe(word, clothes);
            var isOwner = words.AsSpan(done).StartsWith("'s", StringComparison.Ordinal);
            var isShort = isOnlyOne && (isAgain || isOwner);
            var isTwin = called.Any(one => one.Key != number && one.Value == called[number]);
            var text = isShort ? word : called[number];
            var holes = new CalledHoles(text);
            if (!EndsWithArticle(told)) text = MessageText.Format(NameBy(isTwin, isAgain), holes);
            told.Append(char.IsUpper(words[name.Index]) ? $"{char.ToUpperInvariant(text[0])}{text[1..]}" : text);
            if (!isShort) done = SkipSameClothes(words, done, word, clothes);
        }

        return told.Append(words, done, words.Length - done).ToString();
    }

    /// <summary>What stands before somebody: one of two who look the same is another one, and then the other.</summary>
    private static PlacingText NameBy(bool isTwin, bool isAgain) => (isTwin, isAgain) switch
    {
        (false, _) => PlacingText.The,
        (_, false) => PlacingText.Another,
        _ => PlacingText.TheOther
    };

    private static string FindClothes(IReadOnlyList<SeenPerson> people, string number) => people
        .FirstOrDefault(one => one.Number?.ToString(CultureInfo.InvariantCulture) == number)?.Looks
        .TellClothing() ?? "";

    /// <summary>"Woman in the blue dress", "man in black", or the word alone when their clothes aren't known.</summary>
    private static string Describe(string word, string clothes)
    {
        if (clothes.Length == 0) return word;
        // "In black" says so by itself already.
        if (clothes.StartsWith("in ", StringComparison.Ordinal)) return $"{word} {clothes}";

        var worn = new WornHoles(word, clothes);
        return MessageText.Format(PlacingText.InThe, worn);
    }

    private static bool EndsWithArticle(StringBuilder told)
    {
        var words = told.ToString();
        return words.EndsWith(' ') && Articles.Contains(words.TrimEnd().Split(' ')[^1].ToLowerInvariant());
    }

    /// <summary>
    /// Where the words go on once they have told the same clothes again, such as ", a woman in a blue dress,". They go
    /// on right behind the name when they tell anything else.
    /// </summary>
    private static int SkipSameClothes(string words, int from, string word, string clothes)
    {
        string[] worn = clothes.Split(' ');
        if (clothes.Length == 0 || worn[0] == "in") return from;

        var at = from;
        while (Next.Match(words, at) is { Success: true } next)
        {
            var said = next.Groups["said"].Value.ToLowerInvariant();
            if (said != word && !Joining.Contains(said) && !worn.Contains(said)) return from;

            at = next.Index + next.Length;
            if (said != worn[^1]) continue;

            // A comma before it has another behind it.
            return words[from] == ',' && at < words.Length && words[at] == ',' ? at + 1 : at;
        }

        return from;
    }

    /// <summary>A name with its number. Figures that count or measure something are none.</summary>
    [GeneratedRegex(@"\b(?<word>man|woman|child) (?<number>\d{1,3})(?![\w%])(?![.,:]\d)" +
                    "(?! ?(?:years?|hours?|minutes?|" +
                    @"seconds?|times?|met(?:re|er)s?|m|cm|km|feet|steps?|doors?|am|pm)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Names { get; }

    /// <summary>The next word, with a comma before it or none.</summary>
    [GeneratedRegex(@"\G,? (?<said>\w+)")]
    private static partial Regex Next { get; }
}
