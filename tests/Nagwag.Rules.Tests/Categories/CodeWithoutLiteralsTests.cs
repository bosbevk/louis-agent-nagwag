namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Blanking a C# text leaves its code and blanks its comments and literals, character for character: each sample is
/// written as code and literal parts in turn, and only the literal parts must come back as spaces.
/// </summary>
public sealed class CodeWithoutLiteralsTests
{
    /// <summary>A raw string is blanked to its closing quotes, line breaks kept, a quote inside it too.</summary>
    [Test]
    public void ARawString_IsBlanked() =>
        AssertBlanked("var a = ", "\"\"\"\n    Process.Start(\"x\") \"\" done\n    \"\"\"", "; Run();");

    /// <summary>An interpolated raw string is blanked, its hole too, with one dollar and with two.</summary>
    [Test]
    public void AnInterpolatedRawString_IsBlanked() =>
        AssertBlanked(
            "var a = ", "$\"\"\"say {Name(\"}\")} \"\" done\"\"\"", "; var b = ", "$$\"\"\"{ {{x}} } \"\"\"", ";");

    /// <summary>A verbatim string is blanked past its doubled quotes, and a backslash in it ends nothing.</summary>
    [Test]
    public void AVerbatimString_IsBlanked() =>
        AssertBlanked("var a = ", "@\"say \"\"hi\"\" C:\\\"", "; var b = ", "\"a\\\"b\"", "; Run();");

    /// <summary>
    /// An interpolated string is blanked whole, the code in its holes too, past a quote and a brace inside a hole
    /// and a doubled brace that opens none.
    /// </summary>
    [Test]
    public void AnInterpolatedString_IsBlankedWithItsHoles() =>
        AssertBlanked(
            "var a = ", "$\"{map[\"k\"]} and {Pick(\"}\")} {{not a hole}}\"", "; var b = ", "$@\"{x} \"\"q\"\"\"",
            "; Run();");

    /// <summary>A char holding a quote is blanked as a char and starts no string.</summary>
    [Test]
    public void ACharHoldingAQuote_StartsNoString() =>
        AssertBlanked("var q = ", "'\"'", "; var e = ", "'\\''", "; var s = ", "\"a\"", "; Run();");

    /// <summary>A block comment and a line comment are blanked, the block's line break kept.</summary>
    [Test]
    public void Comments_AreBlanked() =>
        AssertBlanked("Run(); ", "/* Process.Start\n still */", " Go(); ", "// Process.Start(\"x\")", "\nStop();");

    /// <summary>Two slashes inside a string are part of the string and start no comment.</summary>
    [Test]
    public void SlashesInsideAString_StartNoComment() =>
        AssertBlanked("var u = ", "\"http://x\"", "; Run();");

    /// <summary>Joins the parts into a sample, and checks that only its literal parts, every second one, go.</summary>
    private static void AssertBlanked(params string[] parts)
    {
        string source = string.Concat(parts);
        string expected = string.Concat(parts.Select((part, index) => index % 2 == 1 ? Spaces(part) : part));

        Assert.That(CodeWithoutLiterals.Blank(source), Is.EqualTo(expected));
    }

    /// <summary>The part with every character but a line break turned into a space.</summary>
    private static string Spaces(string part) =>
        string.Concat(part.Select(character => character == '\n' ? '\n' : ' '));
}
