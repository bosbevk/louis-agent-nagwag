using Nagwag.Devices.Service.Diagnostics;

namespace Nagwag.Devices.Service.Tests.Diagnostics;

/// <summary>
/// A failure's word of why for the log is its type and message on one clean line: every control character, line
/// separator and direction control becomes a space, white space is collapsed and trimmed, and it is cut at 200
/// letters on the edge of a whole character. A driver's own words are cleaned the same way and keep their end.
/// </summary>
public class DiagnosticTextTests
{
    /// <summary>A woman at a computer: three code points joined by a zero-width joiner, five UTF-16 letters.</summary>
    private const string Technologist = "\U0001F469\U0000200D\U0001F4BB";

    /// <summary>The right-to-left override, which would turn the rest of a line around.</summary>
    private const string RightToLeftOverride = "\U0000202E";

    /// <summary>A plain message is kept as it is, behind its type.</summary>
    [Test]
    public void APlainMessage_IsKeptBehindItsType() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException("the sweep lost its place")),
            Is.EqualTo("InvalidOperationException: the sweep lost its place"));

    /// <summary>
    /// A carriage return, a line feed, an escape and a bell can't start a line of their own: each becomes a space, and
    /// the spaces collapse into one.
    /// </summary>
    [Test]
    public void LineBreaksAndControls_BecomeOneSpace() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException("lost\r\nwarn: forged\u001b[2J\u0007 done")),
            Is.EqualTo("InvalidOperationException: lost warn: forged [2J done"));

    /// <summary>
    /// Every character that breaks a line or turns the text's direction becomes a space: the Unicode line and
    /// paragraph separators, the next-line control, and the direction marks, embeddings, overrides and isolates.
    /// </summary>
    [TestCase("\U00002028")]
    [TestCase("\U00002029")]
    [TestCase("\U00000085")]
    [TestCase("\U0000061C")]
    [TestCase("\U0000200E")]
    [TestCase("\U0000200F")]
    [TestCase("\U0000202A")]
    [TestCase("\U0000202B")]
    [TestCase("\U0000202C")]
    [TestCase("\U0000202D")]
    [TestCase(RightToLeftOverride)]
    [TestCase("\U00002066")]
    [TestCase("\U00002067")]
    [TestCase("\U00002068")]
    [TestCase("\U00002069")]
    public void ASeparatorOrADirectionControl_BecomesASpace(string unsafeCharacter) =>
        Assert.That(DiagnosticText.From(new InvalidOperationException($"left{unsafeCharacter}right")),
            Is.EqualTo("InvalidOperationException: left right"));

    /// <summary>Runs of white space become one space, and none is left at either end.</summary>
    [Test]
    public void WhiteSpace_IsCollapsedAndTrimmed() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException("  far \t\t  apart  ")),
            Is.EqualTo("InvalidOperationException: far apart"));

    /// <summary>A message of nothing but white space leaves the type alone.</summary>
    [Test]
    public void ABlankMessage_LeavesTheTypeAlone() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException(" \r\n ")),
            Is.EqualTo("InvalidOperationException"));

    /// <summary>An emoji joined by a zero-width joiner is kept whole: the joiner is not a direction control.</summary>
    [Test]
    public void AJoinedEmoji_IsKeptWhole() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException($"seen by {Technologist}")),
            Is.EqualTo($"InvalidOperationException: seen by {Technologist}"));

    /// <summary>A long message is cut to 200 letters.</summary>
    [Test]
    public void ALongMessage_IsCutTo200() =>
        Assert.That(DiagnosticText.From(new InvalidOperationException(new string('x', 300))),
            Is.EqualTo($"InvalidOperationException: {new string('x', DiagnosticText.MaxLength - 27)}"));

    /// <summary>
    /// An emoji that would cross the 200th letter is left out whole, never split into its parts, even where its first
    /// two code points would still fit.
    /// </summary>
    [Test]
    public void AnEmojiAcrossTheBound_IsLeftOutWhole()
    {
        var before = new string('x', DiagnosticText.MaxLength - 27 - 3);

        var text = DiagnosticText.From(new InvalidOperationException($"{before}{Technologist}tail"));

        Assert.That(text, Is.EqualTo($"InvalidOperationException: {before}"));
    }

    /// <summary>Whatever a message holds, what is kept is never longer than 200 letters and holds no control.</summary>
    [Test]
    public void NoMessage_LeavesAControlOrMoreThan200()
    {
        var message = string.Concat(Enumerable.Repeat($"a\r\n{Technologist}{RightToLeftOverride}\u0007", 60));

        var text = DiagnosticText.From(new InvalidOperationException(message));

        Assert.Multiple(() =>
        {
            Assert.That(text.Length, Is.LessThanOrEqualTo(DiagnosticText.MaxLength));
            Assert.That(text.Where(char.IsControl), Is.Empty);
            // By code point: a comparison by culture ignores the override, and would find it anywhere.
            Assert.That(text.IndexOf(RightToLeftOverride, StringComparison.Ordinal), Is.EqualTo(-1));
        });
    }

    /// <summary>
    /// A driver's own words come out cleaned exactly as the same words in a failure's message do: one rule, whichever
    /// way in.
    /// </summary>
    [Test]
    public void ADriversWords_AreCleanedAsAFailuresMessageIs()
    {
        const string words =
            $"lost /var/lib/head.cal\r\nfail: forged\U0000001B[2J\U00000007 {RightToLeftOverride}{Technologist}  end";
        const string type = "InvalidOperationException: ";

        var asMessage = DiagnosticText.From(new InvalidOperationException(words));

        Assert.That(DiagnosticText.FromEnd(words), Is.EqualTo(asMessage[type.Length..]));
    }

    /// <summary>No words, or only white space and controls, leave nothing to log.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \r\n\t\U00000007 ")]
    public void NoWords_LeaveNothing(string? words) =>
        Assert.That(DiagnosticText.FromEnd(words), Is.Empty);

    /// <summary>Exactly 200 letters of a driver's long words are kept, and they are its last ones.</summary>
    [Test]
    public void ADriversLongWords_KeepTheirLast200()
    {
        var last = new string('y', DiagnosticText.MaxLength);

        Assert.That(DiagnosticText.FromEnd($"{new string('x', 300)}{last}"), Is.EqualTo(last));
    }

    /// <summary>
    /// An emoji that would cross the bound at the start of what is kept is left out whole, even where its last code
    /// point would still fit.
    /// </summary>
    [Test]
    public void AnEmojiAcrossTheStartOfADriversLastWords_IsLeftOutWhole()
    {
        var after = new string('y', DiagnosticText.MaxLength - 3);

        Assert.That(DiagnosticText.FromEnd($"head{Technologist}{after}"), Is.EqualTo(after));
    }

    /// <summary>A cut that lands on the space between two words leaves no space at the start.</summary>
    [Test]
    public void ACutBetweenADriversWords_LeavesNoSpaceAtTheStart()
    {
        var after = new string('y', DiagnosticText.MaxLength - 1);

        Assert.That(DiagnosticText.FromEnd($"head {after}"), Is.EqualTo(after));
    }
}
