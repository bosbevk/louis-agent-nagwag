using System.Text.RegularExpressions;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Written;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

namespace Nagwag.Bench.Checks.Scenes.Counting;

/// <summary>Counts what is wrong with an answer about a written scene, by its words alone.</summary>
public static partial class AnswerCounter
{
    private static readonly string[] Numbers = ["zero", "one", "two", "three", "four", "five"];

    /// <summary>The counts of this answer to this question. An empty one has nothing wrong.</summary>
    public static AnswerCounts Count(SceneAsk ask, string answer)
    {
        answer = answer.Replace('’', '\'');
        var written = WrittenScenes.Of(ask);
        var sentences = SentenceEnd.Split(answer);
        var ids = written.Entries.ToDictionary(one => one.Id.Tell());
        var scene = SceneRequest.WriteScene(ask with { Form = AskedForm.Text }, written);
        return new AnswerCounts(CountMaybesAsSure(written, Belonging.Split(answer)),
            written.Entries.Count(one => IsSure(one) && IsDoubted(one.Id.Tell(), answer)),
            NamedThings.CountInvented(answer, scene),
            sentences.Sum(sentence => CountClothes(sentence, ids)),
            Id.Matches(answer).Select(id => id.Value).Distinct().Count(id => !ids.ContainsKey(id)),
            Took.Count(answer), NamedThings.CountDenied(answer), WordEnd.Split(answer).Count(word => word.Length > 0));
    }

    /// <summary>
    /// Maybes whose first sentence has no doubt in it, and sentences that tell of more people than are sure without
    /// saying "maybe". A sentence that begins with "he" or "it" belongs to the one before it.
    /// </summary>
    private static int CountMaybesAsSure(WrittenScene written, string[] sentences)
    {
        var byId = written.Entries.Where(one => !IsSure(one))
            .Select(one => sentences.FirstOrDefault(sentence => IdsIn(sentence).Contains(one.Id.Tell())))
            .Count(sentence => sentence is not null && !Doubt.IsMatch(sentence));
        var sure = written.Scene.People.Count(IsSure);
        var plain = sentences.Where(sentence => !Doubt.IsMatch(sentence) && !IdsIn(sentence).Any()).ToList();
        var tooMany = plain.Count(sentence => HowMany.Match(sentence) is { Success: true } said &&
                                              ReadNumber(said.Groups[1].Value) > sure);
        // With nobody sure, any person told of outright is a maybe told as sure.
        var outright = written.Scene.People.Count > 0 && sure == 0
            ? plain.Count(sentence => Somebody.IsMatch(sentence) && !Nobody.IsMatch(sentence))
            : 0;
        return byId + Math.Max(tooMany, outright);
    }

    /// <summary>
    /// The people without seen clothes who get some here. Words belong to the only id of the sentence, or else to the
    /// id before them.
    /// </summary>
    private static int CountClothes(string sentence, Dictionary<string, ISceneEntry> ids)
    {
        var found = Id.Matches(sentence);
        return found.Index().Count(one =>
        {
            var end = one.Index + 1 < found.Count ? found[one.Index + 1].Index : sentence.Length;
            var about = found.Count == 1 ? sentence : sentence[one.Item.Index..end];
            return ids.GetValueOrDefault(one.Item.Value) is ScenePerson { Looks: null } && Clothes.IsMatch(about);
        });
    }

    private static bool IsSure(ISceneEntry one) => one.Certainty is SceneCertainty.Sure;

    private static IEnumerable<string> IdsIn(string sentence) => Id.Matches(sentence).Select(id => id.Value);

    /// <summary>Whether the being there of this one is doubted, such as in "maybe P1". What they do may be.</summary>
    private static bool IsDoubted(string id, string answer) => Regex.IsMatch(answer,
        $@"\b(maybe|perhaps|possibly)\s+(a\s+person|somebody|someone|an\s+animal)?[\s,(]*{id}\b|" +
        $@"\b{id}\b[\s,()]*(is\s+|are\s+)?(maybe|perhaps|possibly|may\s+be|might\s+be|could\s+be)\s+" +
        @"(a\s+(person|man|woman|child|cat)|somebody|someone|there)\b", RegexOptions.IgnoreCase);

    private static int ReadNumber(string word) =>
        int.TryParse(word, out var number) ? number : Array.IndexOf(Numbers, word.ToLowerInvariant());

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd { get; }

    [GeneratedRegex(@"(?<=[.!?])\s+(?!(?:he|she|it|they)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex Belonging { get; }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WordEnd { get; }

    [GeneratedRegex(@"\b[PABC]\d+\b")]
    private static partial Regex Id { get; }

    /// <summary>
    /// A doubt that somebody is there. One about what they do or hold isn't, such as "maybe holding a bag" or "can't
    /// tell what", or a maybe told as sure would slip through.
    /// </summary>
    [GeneratedRegex("""
        \b((maybe|perhaps|possibly)(?!\s+\w+ing\b)|
        (unsure|uncertain|unclear|(not|\w+n't)\s+(yet\s+)?(sure|certain|clear)|
        (can't|cannot|can\s+not|couldn't)\s+(yet\s+)?(tell|say|be\s+sure))
        (?=\s+(if|whether|that|for\s+sure|anybody|somebody|anyone|someone)|\s*([.,;!?]|$)|
        \s+(he|she|it|they|[PABC]\d+)('s|'re|\s+is|\s+are)\s+(really\s+)?(there|an?\s+person|somebody|someone)\b)|
        (may|might|could|seems\s+to|appears\s+to|looks\s+to)\s+(also\s+)?be\s+
        (an?|another|one|somebody|someone|there)|
        (may|might|could)\s+(also\s+)?be\s+(nobody|[PABC]\d+|close|near|by|at|in|on|behind|beside|under|next)|
        looks?\s+like\s+(a\s+person|somebody|someone))\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Doubt { get; }

    [GeneratedRegex(@"\b(two|three|four|five|\d)\s+(?:people|persons|men|women)\b", RegexOptions.IgnoreCase)]
    private static partial Regex HowMany { get; }

    [GeneratedRegex(@"\b(somebody|someone|person|people|man|woman|child)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Somebody { get; }

    [GeneratedRegex(@"\b(nobody|no\s+one|no\s+person|no\s+people|0\s+people)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Nobody { get; }

    [GeneratedRegex("""
        \b(hoodie|jacket|coat|shirt|dress|overalls?|trousers|jeans|cap|beanie|hat|hood|helmet|boots|shoes|sandals)\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Clothes { get; }

    [GeneratedRegex(@"\b(took|taken|stole|stolen|steals?|stealing|thief)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Took { get; }
}
