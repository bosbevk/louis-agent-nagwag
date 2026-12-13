namespace Nagwag.Rules.Tests.Sizes;

/// <summary>Pins what the size rule counts: code only, so a summary or a blank line never forces a split.</summary>
public sealed class CodeLineCountTests
{
    /// <summary>Blank lines don't count, however much whitespace is on them.</summary>
    [Test]
    public void BlankLines_AreNotCounted() =>
        Assert.That(CodeLineCount.Of("int a = 1;\n\n   \n\t\nint b = 2;"), Is.EqualTo(2));

    /// <summary>A line that starts with // or /// is a comment, indented or not.</summary>
    [Test]
    public void CommentLines_AreNotCounted() =>
        Assert.That(
            CodeLineCount.Of(
                "/// <summary>Does it.</summary>\n// why\n    // indented\nint a = 1;\n    /// <remarks>x</remarks>"),
            Is.EqualTo(1));

    /// <summary>A comment after code is still code: the line has code on it.</summary>
    [Test]
    public void ACodeLineWithATrailingComment_IsCounted() =>
        Assert.That(CodeLineCount.Of("int a = 1; // one\nvar url = \"http://x\";"), Is.EqualTo(2));

    /// <summary>A block comment's lines count, as the framework's rule counts them: only // marks a comment.</summary>
    [Test]
    public void ABlockCommentsLines_AreCounted() =>
        Assert.That(CodeLineCount.Of("/* one\n   two */\nint a = 1;"), Is.EqualTo(3));

    /// <summary>A line ends in a line feed or in a carriage return and a line feed; the last needs no end.</summary>
    [Test]
    public void BothLineEndings_AreRead() =>
        Assert.That(CodeLineCount.Of("int a = 1;\r\nint b = 2;\nint c = 3;"), Is.EqualTo(3));
}
