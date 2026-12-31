using System.Text.Json;
using static Nagwag.Packs.Watch.Reading.Story.StoryForm;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>
/// Says for the log what an answer in the short form held: which of our own parts were there, of what kind and how
/// many. It never repeats a word or a number the model wrote.
/// </summary>
internal static class FormShape
{
    private static readonly string[] Parts =
    [
        .. new[]
        {
            nameof(Answer.Closeups), nameof(Answer.What), nameof(Answer.People), nameof(Answer.WritingToYou),
            nameof(Answer.Persons), nameof(Answer.Others), nameof(Answer.Changed), nameof(Answer.CannotSee),
            nameof(Answer.Somebody)
        }.Select(NameOf)
    ];

    /// <summary>The shape of this form, such as <c>people null, persons array 0, other 1</c>.</summary>
    public static string Tell(JsonElement form)
    {
        // A name that isn't ours is the model's own word, so those are only counted.
        var others = form.EnumerateObject().Count(part => !Parts.Contains(part.Name));
        return string.Join(", ", [.. Parts.Select(part => $"{part} {TellPart(form, part)}"), $"other {others}"]);
    }

    /// <summary>What kind of thing stands there, with how many entries or letters it has.</summary>
    private static string TellPart(JsonElement form, string part)
    {
        if (!form.TryGetProperty(part, out var said)) return "missing";

        var kind = Enum.GetName(said.ValueKind)!.ToLowerInvariant();
        return said.ValueKind switch
        {
            JsonValueKind.Array => $"{kind} {said.GetArrayLength()}",
            // Between its quotes, so half a letter in it is no trouble.
            JsonValueKind.String => $"{kind} {said.GetRawText().Length - 2}",
            _ => kind
        };
    }
}
