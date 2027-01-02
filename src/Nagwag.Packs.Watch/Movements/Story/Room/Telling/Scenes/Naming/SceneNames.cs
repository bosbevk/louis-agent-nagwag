using System.Text;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;

/// <summary>
/// Puts names for ids and ids for names, since an agent goes by the ids of a scene and the person never reads one.
/// </summary>
/// <param name="all">What everybody and everything in the scene is called.</param>
internal sealed class SceneNames(IReadOnlyList<SceneName> all)
{
    /// <summary>What ends a sentence, after which a name begins with a capital.</summary>
    private const string SentenceEnds = ".!?";

    /// <summary>The figures of the longest id. Longer ones, such as those of a number plate, are no id.</summary>
    private const int MostFigures = 3;

    /// <summary>For a turn with no scene. Every id is unknown to it.</summary>
    public static SceneNames None { get; } = new([]);

    /// <summary>What this id is called; the words themselves when they are no id of the scene.</summary>
    public string FindName(string id) =>
        all.FirstOrDefault(one => one.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase))?.Name ?? id;

    /// <summary>
    /// These words with a name for each id. One that isn't in the scene becomes "somebody" or "something".
    /// </summary>
    public string WriteNames(string words)
    {
        var written = new StringBuilder();
        var before = "";
        for (var at = 0; at < words.Length;)
        {
            var end = at;
            while (end < words.Length && char.IsLetterOrDigit(words[end])) end++;
            if (end == at)
            {
                // Only a word right before a name can double it, such as "maybe" or "man".
                if (words[at] != ' ') before = "";
                written.Append(words[at++]);
                continue;
            }

            var word = words[at..end];
            var name = FindName(word);
            if (name == word && IsId(word)) name = NameUnknown(word);
            if (name != word && before.Length > 0 && name.EndsWith($" {before}", StringComparison.OrdinalIgnoreCase))
            {
                // "The van C1" has its name already.
                written.Length = written.ToString().TrimEnd().Length;
                at = end;
                continue;
            }

            if (name != word) word = Fit(name, before, written);
            written.Append(word);
            (before, at) = (word, end);
        }

        // Two who are both "a woman" are two, so only a name that is one's alone can be said twice of the same one.
        return all.Where(one => one.IsTheirsAlone).Select(one => one.Name)
            .Aggregate(DoubledName.MendNameless(written.ToString()), DoubledName.Mend);
    }

    /// <summary>
    /// These words with an id for each name that is one's alone. The longest names go first, or "the blue van" would
    /// lose its end to a shorter one.
    /// </summary>
    public string WriteIds(string words) => all.Where(one => one.IsTheirsAlone)
        .OrderByDescending(one => one.Name.Length).Aggregate(words, WriteId);

    /// <summary>The name without what stands before it already, and with a capital where a sentence begins.</summary>
    private static string Fit(string name, string before, StringBuilder written)
    {
        var first = name.Split(' ')[0];
        if (first.Length < name.Length && first.Equals(before, StringComparison.OrdinalIgnoreCase))
            return name[(first.Length + 1)..];

        var last = written.ToString().TrimEnd().LastOrDefault();
        return last == default || SentenceEnds.Contains(last) ? $"{char.ToUpperInvariant(name[0])}{name[1..]}" : name;
    }

    private static string WriteId(string words, SceneName one)
    {
        for (var at = 0; (at = words.IndexOf(one.Name, at, StringComparison.OrdinalIgnoreCase)) >= 0;)
        {
            var end = at + one.Name.Length;
            var isWhole = (at == 0 || !char.IsLetterOrDigit(words[at - 1])) &&
                          (end == words.Length || !char.IsLetterOrDigit(words[end]));
            if (isWhole) words = $"{words[..at]}{one.Id}{words[end..]}";
            at += isWhole ? one.Id.Length : 1;
        }

        return words;
    }

    private static bool IsId(string word) =>
        word.Length is > 1 and <= MostFigures + 1 && word[1] != '0' && word.Skip(1).All(char.IsAsciiDigit) &&
        Enum.GetValues<SceneIdKind>().Any(kind => word.StartsWith(kind.Wire(), StringComparison.Ordinal));

    private static string NameUnknown(string id) =>
        MessageText.Format(id.StartsWith(SceneIdKind.Person.Wire(), StringComparison.Ordinal)
            ? SceneMessage.Somebody
            : SceneMessage.Something);
}
