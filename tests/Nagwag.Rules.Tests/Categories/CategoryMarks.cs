namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Reads what an attribute section says of NUnit's category: an attribute named Integration, Category by any spelling
/// of its name, and a Category = argument on any attribute. A value that isn't one plain literal is unreadable, never
/// guessed.
/// </summary>
public static class CategoryMarks
{
    /// <summary>The category that keeps a test out of the unit run, and an attribute's name that sets it.</summary>
    private const string Integration = "Integration";

    /// <summary>The short name of the attribute that sets a category, and of the argument that does.</summary>
    private const string CategoryName = "Category";

    /// <summary>What each attribute in one section says of the category.</summary>
    public static IEnumerable<CategoryReading> ReadSection(string code, string source, Range section) =>
        AttributeSections.FindParts(code, section).SelectMany(attribute => ReadAttribute(code, source, attribute));

    /// <summary>
    /// What one attribute says of the category: an attribute named Integration is the mark, Category's one value is
    /// read, and any other attribute is read by its Category = arguments.
    /// </summary>
    private static IEnumerable<CategoryReading> ReadAttribute(string code, string source, Range attribute)
    {
        string name = AttributeSections.NameOf(code[attribute]);
        int open = code.IndexOf('(', attribute.Start.Value, attribute.End.Value - attribute.Start.Value);
        if (name == Integration) return [CategoryReading.Integration];
        if (open < 0) return name == CategoryName ? [CategoryReading.Unreadable] : [];

        int close = AttributeSections.FindClosing(code, open, '(', ')');
        if (name == CategoryName) return [ReadValue(code, source, new Range(open + 1, close), listed: false)];

        return AttributeSections.FindParts(code, new Range(open, close + 1))
            .Select(argument => FindNamedCategory(code, argument)).OfType<Range>()
            .Select(value => ReadValue(code, source, value, listed: true));
    }

    /// <summary>Where the value of a "Category = ..." argument stands, or nothing for another argument.</summary>
    private static Range? FindNamedCategory(string code, Range argument)
    {
        string written = code[argument].TrimStart();
        if (!written.StartsWith(CategoryName, StringComparison.Ordinal)) return null;

        string rest = written[CategoryName.Length..].TrimStart();
        if (!rest.StartsWith('=') || rest.StartsWith("==", StringComparison.Ordinal)) return null;

        return new Range(code.IndexOf('=', argument.Start.Value) + 1, argument.End);
    }

    /// <summary>
    /// Whether a value names Integration, trimmed as NUnit trims it and, as a list, split at its commas. Anything but
    /// one plain literal in its place is unreadable.
    /// </summary>
    private static CategoryReading ReadValue(string code, string source, Range value, bool listed)
    {
        string? literal = ReadLiteral(code[value], source[value]);
        if (literal is null) return CategoryReading.Unreadable;

        string[] names = listed ? literal.Split(',') : [literal];

        return names.Any(name => name.Trim() == Integration) ? CategoryReading.Integration : CategoryReading.None;
    }

    /// <summary>
    /// The text of the one plain literal that stands here: "..." with no escape, @"..." or a raw """...""". Code, a
    /// comment, an interpolation or two literals in its place give nothing.
    /// </summary>
    private static string? ReadLiteral(string code, string source)
    {
        if (!string.IsNullOrWhiteSpace(code)) return null;

        string text = source.Trim();
        int quotes = text.TakeWhile(character => character == '"').Count();
        string fence = quotes >= 3 ? new string('"', quotes) : "\"";

        return text switch
        {
            ['@', ..] => Unquoted(text[1..], fence, inside => !inside.Contains('"')),
            _ when quotes >= 3 => Unquoted(text, fence, inside => !inside.Contains(fence, StringComparison.Ordinal)),
            _ => Unquoted(text, fence, inside => inside.IndexOfAny(['"', '\\']) < 0)
        };
    }

    /// <summary>What stands between the fences, when the text opens and closes with them and it's plain.</summary>
    private static string? Unquoted(string text, string fence, Func<string, bool> plain)
    {
        bool fenced = text.Length >= 2 * fence.Length && text.StartsWith(fence, StringComparison.Ordinal) &&
                      text.EndsWith(fence, StringComparison.Ordinal);
        if (!fenced) return null;

        string inside = text[fence.Length..^fence.Length];

        return plain(inside) ? inside : null;
    }

    /// <summary>What an attribute says of the Integration category.</summary>
    public enum CategoryReading
    {
        None,
        Integration,
        Unreadable
    }
}
