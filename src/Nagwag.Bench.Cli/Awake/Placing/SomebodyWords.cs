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

    /// <summary>What stands before somebody who isn't seen now.</summary>
    private static readonly string[] BeforeOneUnseen =
        ["don't see ", "do not see ", "can't see ", "cannot see ", "no longer see "];

    private const string OrAnother = " or ";

    /// <summary>Every word a person is called by in the AI's or the program's words.</summary>
    private static readonly string[] PersonWords =
        [.. Enum.GetValues<PersonWord>().Select(word => word.Wire()), MessageText.Format(PlacingText.Somebody)];

    /// <summary>These words with nobody in them called "person 1".</summary>
    public static string Tell(string words)
    {
        var name = $"{PersonWord.Person.Wire()} ";
        var told = new StringBuilder();
        string? first = null;
        var (done, isUnseen) = (0, false);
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
            isUnseen = BeforeOneUnseen.Any(one =>
                           words.AsSpan(0, at).EndsWith(one, StringComparison.OrdinalIgnoreCase)) ||
                       (isUnseen && words.AsSpan(done, at - done) is OrAnother);
            var called = MessageText.Format((isOfBefore, isUnseen, number == first) switch
            {
                (true, _, _) => PlacingText.SomebodyOfBefore,
                (_, true, _) when NamesAnother(words[..at], number) => PlacingText.TheOtherPerson,
                (_, true, _) => PlacingText.Them,
                (_, _, true) => PlacingText.Somebody,
                _ => PlacingText.SomebodyElse
            });
            told.Append(char.IsUpper(words[at]) ? $"{char.ToUpperInvariant(called[0])}{called[1..]}" : called);

            // "From before" says that already.
            var saysAgain = isOfBefore && words.AsSpan(end).StartsWith(Again, StringComparison.OrdinalIgnoreCase);
            done = saysAgain ? end + Again.Length : end;
        }

        return told.Append(words, done, words.Length - done).ToString();
    }

    /// <summary>Whether these words name anybody but the one with this number, so "them" could be either.</summary>
    private static bool NamesAnother(string words, string number)
    {
        var all = words.Split([' ', ',', '.', ';', ':', '!', '?', '\''], StringSplitOptions.RemoveEmptyEntries);
        return all.Index().Any(word => PersonWords.Contains(word.Item, StringComparer.OrdinalIgnoreCase) &&
                                       all.ElementAtOrDefault(word.Index + 1) != number);
    }

    private static int Find(string words, string name, int from) =>
        words.IndexOf(name, from, StringComparison.OrdinalIgnoreCase);

    private static int FindNumberEnd(string words, int from)
    {
        while (from < words.Length && char.IsAsciiDigit(words[from])) from++;
        return from;
    }
}
