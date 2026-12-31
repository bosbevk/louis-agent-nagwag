using Nagwag.Packs.Watch.Marks;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;

/// <summary>Finds what an AI's words say of people, for a photo that shows nobody for sure.</summary>
internal static class PeoplesWords
{
    private static readonly char[] Ends = ['.', '!', '?', '\n', ';'];

    /// <summary>These words without each sentence that may speak of a person; empty when all of them do.</summary>
    public static string TakeOut(string words)
    {
        var kept = new List<string>();
        for (var from = 0; from < words.Length;)
        {
            var end = words.IndexOfAny(Ends, from);
            var until = end < 0 ? words.Length : end + 1;
            var sentence = words[from..until];
            if (!MarkKinds.MayMeanAPerson(sentence)) kept.Add(sentence);
            from = until;
        }

        return string.Concat(kept).Trim();
    }
}
