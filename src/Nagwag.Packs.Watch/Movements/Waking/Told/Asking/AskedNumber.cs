using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

/// <summary>
/// What a model wrote where the number of something told goes. A small one may write words there, or a person's number.
/// </summary>
/// <param name="Number">The number of what was told; 0 for none.</param>
/// <param name="Person">A person's own number, as in "man 1"; none when it names nobody so.</param>
/// <param name="IsLoose">Whether the number only stood among other words, so it may mean something else.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record AskedNumber(int Number, int? Person = null, bool IsLoose = false)
{
    private static readonly AskedNumber None = new(0);

    private static readonly HashSet<string> PersonWords =
        new(Enum.GetValues<PersonWord>().Select(word => word.Wire()), StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads it. Words with no figure in them, or with several, name no number.</summary>
    public static AskedNumber Read(string? written)
    {
        var text = (written ?? "").Trim();
        // A whole number may come as 1.0 too.
        const NumberStyles wholeOnes = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (int.TryParse(text, wholeOnes, CultureInfo.InvariantCulture, out var whole)) return new AskedNumber(whole);

        // A time such as 13:37 stays one word, and so is no figure.
        var words = text.Split([' ', ',', '.', '#', '(', ')', '"', '\''], StringSplitOptions.RemoveEmptyEntries);
        if (words.Index().Where(word => word.Item.All(char.IsAsciiDigit)).ToList() is not [var figure] ||
            !int.TryParse(figure.Item, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return None;

        return figure.Index > 0 && PersonWords.Contains(words[figure.Index - 1])
            ? None with { Person = number }
            : new AskedNumber(number, IsLoose: true);
    }
}
