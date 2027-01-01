using System.Globalization;
using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>
/// Reads one field at a time and notes what was wrong, so an odd word costs that field alone.
/// </summary>
internal sealed class FormFields
{
    /// <summary>What the form says when the picture doesn't let the model tell.</summary>
    private const string CannotTell = "cannot_tell";

    /// <summary>The words models write for nothing at all.</summary>
    private static readonly string[] Nothing = ["", "none", "nothing", "null", "empty"];

    private readonly List<FormFault> _faults = [];

    /// <summary>What was wrong, each once, in the order it was found.</summary>
    public IReadOnlyList<FormFault> Faults => [.. _faults.Distinct()];

    /// <summary>Notes that this was wrong.</summary>
    public void Note(FormFault fault) => _faults.Add(fault);

    /// <summary>The choice by this name, or this one when it is missing or no word of the form's.</summary>
    public T ReadChoice<T>(JsonElement entry, string name, T otherwise)
        where T : struct, Enum => FindChoice<T>(entry, name) ?? otherwise;

    /// <summary>
    /// The choice by this name; none when it is missing or no word of the form's. Capitals and spaces are no
    /// difference, since a small model minds neither.
    /// </summary>
    public T? FindChoice<T>(JsonElement entry, string name)
        where T : struct, Enum
    {
        if (FindText(entry, name) is not { } text)
        {
            Note(FormFault.PartMissing);
            return null;
        }

        if (ChoiceOf<T>(text) is { } choice) return choice;

        Note(FormFault.WordNotOnTheList);
        return null;
    }

    /// <summary>The choice this one word of a list names, or this one when it is no word of the form's.</summary>
    public static T ChoiceIn<T>(JsonElement word, T otherwise)
        where T : struct, Enum => ChoiceOf<T>(TextFrom(word) ?? "") ?? otherwise;

    /// <summary>The whole number by this name, also when it is written as a text; none for anything else.</summary>
    public static int? FindNumber(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var said) ? NumberFrom(said) : null;

    /// <summary>The whole numbers in the list by this name, each missing when it is anything else.</summary>
    public static IReadOnlyList<int?> ReadNumbers(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var list) && list.ValueKind is JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(NumberFrom)]
            : [];

    /// <summary>Whether this is said to be so, also when it is written as a text.</summary>
    public static bool IsSaid(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var said) && (said.ValueKind is JsonValueKind.True ||
            string.Equals(TextFrom(said)?.Trim(), "true", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The words by this name, cleaned for a screen, with nothing of origin and cut to so many letters. They are
    /// empty for nothing, and none when the model can't tell or gave none.
    /// </summary>
    public string? FindWords(JsonElement entry, string name, int letters)
    {
        if (FindText(entry, name) is not { } text) return null;

        if (OutsideWords.CountLetters(text) > letters) Note(FormFault.LineTooLong);
        // Before the cut, which could leave half of such a word.
        var free = OriginWords.TakeOut(OutsideWords.Clean(text, int.MaxValue));
        var words = OutsideWords.Clean(free, letters).Trim().TrimEnd('.');
        var plain = words.Replace(' ', '_').ToLowerInvariant();
        if (plain is CannotTell or "can't_tell") return null;

        return Nothing.Contains(plain) ? "" : words;
    }

    /// <summary>The choice this word names, whatever its capitals and spaces; none when it names none.</summary>
    private static T? ChoiceOf<T>(string text)
        where T : struct, Enum
    {
        var word = Flatten(text);
        foreach (var choice in Enum.GetValues<T>())
        {
            if (Flatten(choice.Wire()) == word) return choice;
        }

        return null;

        static string Flatten(string said) => said.Trim().Replace(' ', '_').Replace('-', '_').ToLowerInvariant();
    }

    /// <summary>A text by this name, or a number as one.</summary>
    private static string? FindText(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var said) ? TextFrom(said) : null;

    /// <summary>What is written here; none when it is no text or number, or half a letter.</summary>
    private static string? TextFrom(JsonElement said)
    {
        if (said.ValueKind is JsonValueKind.Number) return said.GetRawText();
        if (said.ValueKind is not JsonValueKind.String) return null;

        try
        {
            return said.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static int? NumberFrom(JsonElement said) =>
        int.TryParse(TextFrom(said), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
}
