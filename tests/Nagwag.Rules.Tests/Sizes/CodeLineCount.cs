namespace Nagwag.Rules.Tests.Sizes;

/// <summary>
/// Counts the lines of code in a file's text, the way the size rule does: a line counts unless, once trimmed, it
/// is empty or starts with <c>//</c>, which covers <c>///</c>.
/// </summary>
public static class CodeLineCount
{
    /// <summary>The number of lines of code in this text.</summary>
    public static int Of(string text) =>
        text.Split('\n').Select(line => line.Trim())
            .Count(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal));
}
