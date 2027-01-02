using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// Reads a reading's form part by part and line by line. Whatever can't be used is left out and noted, and the rest
/// stands.
/// </summary>
/// <param name="form">The form, an object.</param>
/// <param name="pictures">How many pictures the model was sent.</param>
/// <param name="room">The lines each list is held to, and the letters each line.</param>
internal sealed class ReadingParts(JsonElement form, int pictures, FormRoom room)
{
    private readonly List<FormFault> _faults = [];

    /// <summary>All of the form that can be used, with what was wrong with the rest.</summary>
    public PictureReading Read()
    {
        var seen = ReadList(nameof(PictureReading.Seen), ReadSeen);
        var cannotTell = ReadList(nameof(PictureReading.CannotTell), ReadWords);
        return new PictureReading(seen, cannotTell, ReadPeople(), ReadWriting())
        {
            Faults = [.. _faults.Distinct()]
        };
    }

    /// <summary>The lines of this list that can be read, the first ones when there are more than fit.</summary>
    private IReadOnlyList<TLine> ReadList<TLine>(string name, Func<JsonElement, TLine?> read)
        where TLine : class
    {
        if (Find(form, name) is not { ValueKind: JsonValueKind.Array } list)
        {
            _faults.Add(FormFault.PartMissing);
            return [];
        }

        var kept = new List<TLine>();
        foreach (var entry in list.EnumerateArray())
        {
            if (kept.Count == room.Lines)
            {
                _faults.Add(FormFault.TooMany);
                break;
            }

            if (read(entry) is { } line) kept.Add(line);
            else _faults.Add(FormFault.BrokenEntry);
        }

        return kept;
    }

    /// <summary>
    /// One thing that was seen; none without words, or when it names no picture or one that wasn't sent, since it could
    /// then be about another photo.
    /// </summary>
    private SeenLine? ReadSeen(JsonElement line)
    {
        if (Find(line, nameof(SeenLine.Pictures)) is not { ValueKind: JsonValueKind.Array } named) return null;

        int?[] numbers =
        [
            .. named.EnumerateArray().Select(number =>
                number.ValueKind is JsonValueKind.Number && number.TryGetInt32(out var read) ? read : (int?)null)
        ];
        if (numbers.Length == 0 || !numbers.All(number => number >= 1 && number <= pictures)) return null;

        return Find(line, nameof(SeenLine.What)) is { } what && ReadWords(what) is { } words
            ? new SeenLine(words, [.. numbers.OfType<int>()])
            : null;
    }

    /// <summary>
    /// These words as a screen may show them, with nothing of origin and cut to their room; none when they say nothing.
    /// </summary>
    private string? ReadWords(JsonElement said)
    {
        if (FindText(said) is not { } words) return null;

        var clean = OutsideWords.Clean(OriginWords.TakeOut(OutsideWords.Clean(words, int.MaxValue)), room.Letters);
        if (string.IsNullOrWhiteSpace(clean)) return null;

        if (OutsideWords.CountLetters(words) > room.Letters) _faults.Add(FormFault.LineTooLong);
        return clean;
    }

    /// <summary>How many people; that it can't be told when that isn't said in one of the form's own words.</summary>
    private PeopleSeen ReadPeople()
    {
        if (Find(form, nameof(PictureReading.People)) is not { } said || FindText(said) is not { } word)
        {
            _faults.Add(FormFault.PartMissing);
            return PeopleSeen.CannotTell;
        }

        foreach (var people in Enum.GetValues<PeopleSeen>())
            if (people.Wire().Equals(word, StringComparison.OrdinalIgnoreCase))
                return people;

        _faults.Add(FormFault.WordNotOnTheList);
        return PeopleSeen.CannotTell;
    }

    /// <summary>
    /// Whether writing seems meant for the reader. When that isn't said it may be, which is the careful side.
    /// </summary>
    private bool ReadWriting()
    {
        if (Find(form, nameof(PictureReading.WritingToYou)) is { ValueKind: JsonValueKind.True or JsonValueKind.False }
            said)
            return said.GetBoolean();

        _faults.Add(FormFault.PartMissing);
        return true;
    }

    /// <summary>The part by this name; none when it isn't there, or is there twice and may say two things.</summary>
    private static JsonElement? Find(JsonElement whole, string name)
    {
        if (whole.ValueKind is not JsonValueKind.Object) return null;

        var wire = JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
        JsonProperty[] found = [.. whole.EnumerateObject().Where(part => part.NameEquals(wire))];
        return found is [var only] ? only.Value : null;
    }

    /// <summary>The text here; none when it is no text, or holds half a letter.</summary>
    private static string? FindText(JsonElement said)
    {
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
}
