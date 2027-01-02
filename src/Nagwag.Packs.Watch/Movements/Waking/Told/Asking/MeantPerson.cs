using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AskToldTool;
using Nagwag.Packs.Watch.Messages.AskToldTool.Holes;

namespace Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

/// <summary>Whom of the people with a box on a photo a question is about, each called by their clothes.</summary>
internal static class MeantPerson
{
    /// <summary>Words that point at somebody by their place, or at several. The whole photo answers those.</summary>
    private static readonly string[] NeedsAll =
    [
        "all", "and", "both", "center", "centre", "children", "everybody", "everyone", "left", "men", "middle",
        "people", "right", "women"
    ];

    /// <summary>The one with this number, the only one there is, or the one whose clothes the question tells.</summary>
    /// <param name="marks">What has a box on the photo; none when nobody asked.</param>
    /// <param name="question">The question, which may say who is meant.</param>
    /// <param name="person">The person's own number, if the model gave one.</param>
    public static LabelledMark? Find(LabelledMarks? marks, string question, int? person)
    {
        if (marks?.Somebody is not { Count: > 0 } there) return null;
        if (FindNumber(marks, person) is { } numbered) return numbered;
        if (there is [var only]) return only;

        var asked = Split(question);
        var fitting = there.GroupBy(one => Split($"{WordOf(one)} {one.Clothing}").Count(asked.Contains))
            .MaxBy(group => group.Key)!;
        return fitting.Key > 0 && fitting.ToList() is [var best] ? best : null;
    }

    /// <summary>The one on this photo who has this number in the chat.</summary>
    public static LabelledMark? FindNumber(LabelledMarks? marks, int? person) =>
        person?.ToString(CultureInfo.InvariantCulture) is { } number
            ? marks?.Somebody.FirstOrDefault(one => one.Label.EndsWith($" {number}", StringComparison.Ordinal))
            : null;

    /// <summary>
    /// Who can be meant, each by their clothes; none when those don't tell them apart or the question needs them all.
    /// </summary>
    public static string? TellChoice(LabelledMarks? marks, string question)
    {
        List<string> there = [.. (marks?.Somebody ?? []).Select(Describe).Distinct()];
        return there.Count < 2 || Split(question).Overlaps(NeedsAll) ? null : string.Join(", ", there);
    }

    /// <summary>"The man in the red jacket", "the man in black", or "the man" when nobody saw their clothes.</summary>
    public static string Describe(LabelledMark one)
    {
        var (word, clothes) = (WordOf(one), one.Clothing);
        var worn = new DressedHoles(word, clothes);
        return clothes switch
        {
            "" => MessageText.Format(AskToldToolMessage.Undressed, new UndressedHoles(word)),
            // "In black" says so by itself already.
            _ when clothes.StartsWith("in ", StringComparison.Ordinal) =>
                MessageText.Format(AskToldToolMessage.DressedAll, worn),
            _ => MessageText.Format(AskToldToolMessage.Dressed, worn)
        };
    }

    /// <summary>Man, woman, child or person: their name without its number.</summary>
    private static string WordOf(LabelledMark one) => one.Label.Split(' ')[0];

    private static HashSet<string> Split(string words) => new(
        new string([.. words.Select(letter => char.IsLetter(letter) ? letter : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(word => word is not "in"),
        StringComparer.OrdinalIgnoreCase);
}
