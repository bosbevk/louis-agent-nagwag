using System.Text;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Telling.Names;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Bench.Cli.Awake.Placing;

/// <summary>
/// Calls whoever is only known as a person "somebody", as a neighbour would. The number is the program's own. A
/// man or a woman goes by what they wear, in <see cref="WornNames"/>.
/// </summary>
internal static class SomebodyWords
{
    private const string Again = " again";

    /// <summary>What stands before somebody the newest one is held against.</summary>
    private static readonly string[] BeforeOneOfBefore = ["like ", "it's ", "isn't "];

    /// <summary>These words with nobody in them called "person 1".</summary>
    public static string Tell(string words)
    {
        var name = $"{PersonWord.Person.Wire()} ";
        var told = new StringBuilder();
        string? first = null;
        var done = 0;
        for (var at = Find(words, name, 0); at >= 0; at = Find(words, name, at + 1))
        {
            var end = FindNumberEnd(words, at + name.Length);
            var isNumber = end > at + name.Length && (end == words.Length || !char.IsLetter(words[end]));
            if (!isNumber || (at > 0 && char.IsLetterOrDigit(words[at - 1]))) continue;

            told.Append(words, done, at - done);
            var number = words[(at + name.Length)..end];
            var isOfBefore = BeforeOneOfBefore.Any(one =>
                words.AsSpan(0, at).EndsWith(one, StringComparison.OrdinalIgnoreCase));
            if (!isOfBefore) first ??= number;
            var called = (isOfBefore, number == first) switch
            {
                (true, _) => MessageText.Format(PlacingText.SomebodyOfBefore),
                (_, true) => MessageText.Format(PlacingText.Somebody),
                _ => MessageText.Format(PlacingText.SomebodyElse)
            };
            told.Append(char.IsUpper(words[at]) ? $"{char.ToUpperInvariant(called[0])}{called[1..]}" : called);

            // "From before" says that already.
            var saysAgain = isOfBefore && words.AsSpan(end).StartsWith(Again, StringComparison.OrdinalIgnoreCase);
            done = saysAgain ? end + Again.Length : end;
        }

        return told.Append(words, done, words.Length - done).ToString();
    }

    private static int Find(string words, string name, int from) =>
        words.IndexOf(name, from, StringComparison.OrdinalIgnoreCase);

    private static int FindNumberEnd(string words, int from)
    {
        while (from < words.Length && char.IsAsciiDigit(words[from])) from++;
        return from;
    }
}
