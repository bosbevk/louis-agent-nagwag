namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Reads the attribute sections of C# code whose comments and literals are blanked: where each section stands, the
/// attributes in it by their short names, whether one makes a method a test, and the class bodies around them.
/// </summary>
public static class AttributeSections
{
    /// <summary>The ending an attribute's class name has and its use may leave off.</summary>
    private const string AttributeEnding = "Attribute";

    /// <summary>NUnit's seven attributes that make a method a test; a parameter's [Values] alone makes none.</summary>
    private static readonly HashSet<string> TestNames =
        ["Test", "TestCase", "TestCaseSource", "Theory", "Combinatorial", "Pairwise", "Sequential"];

    /// <summary>
    /// Every attribute section in the code, from its opening bracket to its closing one: a bracket at the start of
    /// a member or a statement, where an index or a collection never stands.
    /// </summary>
    public static List<Range> Find(string code)
    {
        List<Range> sections = [];
        for (int at = 0; at < code.Length; at++)
        {
            if (code[at] != '[') continue;

            int before = at - 1;
            while (before >= 0 && char.IsWhiteSpace(code[before])) before--;
            if (before >= 0 && code[before] is not ('{' or '}' or ';' or ']')) continue;

            sections.Add(new Range(at, FindClosing(code, at, '[', ']') + 1));
        }

        return sections;
    }

    /// <summary>The run of attribute sections right above a declaration, over its modifiers.</summary>
    public static List<Range> FindRunAbove(string code, List<Range> sections, int keyword)
    {
        List<Range> run = [];
        int at = keyword - 1;
        while (at >= 0 && (char.IsWhiteSpace(code[at]) || char.IsLetter(code[at]))) at--;

        while (at >= 0 && code[at] == ']')
        {
            int index = sections.FindIndex(section => section.End.Value == at + 1);
            if (index < 0) break;

            run.Add(sections[index]);
            at = sections[index].Start.Value - 1;
            while (at >= 0 && char.IsWhiteSpace(code[at])) at--;
        }

        return run;
    }

    /// <summary>
    /// The parts between the commas inside a bracketed place, a comma in a nested bracket left alone: a section's
    /// attributes, or an attribute's arguments.
    /// </summary>
    public static List<Range> FindParts(string code, Range bracketed)
    {
        List<Range> parts = [];
        int depth = 0, start = bracketed.Start.Value + 1, end = bracketed.End.Value - 1;
        for (int at = start; at <= end; at++)
        {
            char character = at < end ? code[at] : ',';
            depth += character switch { '(' or '[' => 1, ')' or ']' => -1, _ => 0 };
            if (character != ',' || depth != 0) continue;

            parts.Add(new Range(start, at));
            start = at + 1;
        }

        return parts;
    }

    /// <summary>The names of the attributes in one section, with no target, namespace or Attribute ending.</summary>
    public static IEnumerable<string> NamesIn(string code, Range section) =>
        FindParts(code, section).Select(attribute => NameOf(code[attribute]));

    /// <summary>Whether one of the section's attributes makes a method a test.</summary>
    public static bool NamesATest(string code, Range section) => NamesIn(code, section).Any(TestNames.Contains);

    /// <summary>
    /// One attribute's short name: "method: NUnit.Framework.TestAttribute(1)" is "Test", and "TestCase&lt;int&gt;(1)"
    /// is "TestCase".
    /// </summary>
    public static string NameOf(string attribute)
    {
        string name = attribute.Split('(', '<')[0].Split(':', '.')[^1].Trim();

        return name.EndsWith(AttributeEnding, StringComparison.Ordinal) ? name[..^AttributeEnding.Length] : name;
    }

    /// <summary>The body of a class, between its braces, or nothing for a class declared with no body.</summary>
    public static Range FindBody(string code, int afterName)
    {
        int open = code.IndexOfAny(['{', ';'], afterName);
        if (open < 0 || code[open] == ';') return new Range(afterName, afterName);

        return new Range(open, FindClosing(code, open, '{', '}') + 1);
    }

    /// <summary>The innermost of these class bodies that holds this place, or none when no body does.</summary>
    public static Range? FindOwner(IEnumerable<Range> bodies, int at) =>
        bodies.Where(body => body.Start.Value < at && at < body.End.Value)
            .Select(body => (Range?)body)
            .MaxBy(body => body!.Value.Start.Value);

    /// <summary>Where the bracket opened here closes, counting the brackets nested in it.</summary>
    public static int FindClosing(string code, int open, char opening, char closing)
    {
        int depth = 0;
        for (int at = open; at < code.Length; at++)
        {
            char character = code[at];
            depth += character == opening ? 1 : 0;
            depth -= character == closing ? 1 : 0;
            if (depth == 0) return at;
        }

        return code.Length - 1;
    }
}
