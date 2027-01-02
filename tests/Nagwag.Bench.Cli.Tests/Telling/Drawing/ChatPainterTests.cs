using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing;

/// <summary>A line given to the framework comes out as ours, and all else that is written stays as it was.</summary>
public sealed class ChatPainterTests
{
    /// <summary>
    /// The framework's star and indent are gone, whether it writes in colour and piece by piece, or in one.
    /// </summary>
    [TestCase(true, "", "\e[36m", "* ", "\e[0m")]
    [TestCase(false, "* ")]
    public void ALine_IsDrawnAsOurs(bool hasColour, string beside, params string[] before)
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour, () => 80, TimeProvider.System);
        var slip = "";
        painter.Draw(given =>
        {
            slip = given;
            return _ => true;
        })("Here it is.");

        foreach (var piece in before) painter.Write(piece);
        painter.Write($"{beside}{slip}\r\n");

        var expected = hasColour ? "  \e[38;2;255;255;255mHere it is.\e[0m" : "  Here it is.";
        Assert.That(screen.ToString(), Is.EqualTo($"{expected}{Environment.NewLine}"));
    }

    /// <summary>A line that waits can be put in other words, and once it is shown it can't.</summary>
    [Test]
    public void AWaitingLine_TakesNewWords_UntilItIsShown()
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: false, () => 80, TimeProvider.System);
        var (slip, waits) = ("", true);
        var replace = painter.Draw(given =>
        {
            slip = given;
            return next =>
            {
                if (waits) slip = next;
                return waits;
            };
        })("One.")!;

        Assert.That(replace("Two."), Is.True);
        waits = false;
        Assert.That(replace("Three."), Is.False);
        painter.Write($"* {slip}\n");

        Assert.That(screen.ToString(), Is.EqualTo($"  Two.{Environment.NewLine}"));
    }

    /// <summary>
    /// A closed chat takes no line. What a sensor noticed until then is written all the same, and nothing else.
    /// </summary>
    [Test]
    public void AClosedChat_StillShowsWhatASensorNoticed()
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: false, () => 80, TimeProvider.System);
        var show = painter.Draw(_ => null);

        show(new ChatText("21:05:12 Noticed.") { Voice = ChatVoice.Sensor, NoticedAt = DateTimeOffset.UnixEpoch });
        show("Somebody is there.");

        Assert.That(screen.ToString().ReplaceLineEndings("\n"), Is.EqualTo("\n● 21:05:12  Noticed\n"));
    }

    /// <summary>
    /// One empty row stands over "You:" however often it is drawn again, and the next line comes in its place. Once a
    /// person's row has ended, nothing above it is touched.
    /// </summary>
    [Test]
    public void OneEmptyRow_StandsOverYou()
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: false, () => 80, TimeProvider.System);
        var slip = "";
        var show = painter.Draw(given =>
        {
            slip = given;
            return _ => true;
        });
        var line = Environment.NewLine;

        show("One.");
        foreach (var piece in (string[])[$"* {slip}\n", "\r\e[0J", "You: ", "\r\e[0J", "You: h"]) painter.Write(piece);
        show("Two.");
        foreach (var piece in (string[])["\r\e[0J", $"* {slip}\n", "You: h", "\n", "Assistant: You: "])
            painter.Write(piece);
        show("Three.");
        painter.Write($"\n* {slip}\n");

        Assert.That(screen.ToString(), Is.EqualTo(
            $"  One.{line}\r\e[0J{line}You: \r\e[0JYou: h\r\e[0J\e[1A\r\e[0J  Two.{line}{line}You: h\n" +
            $"Assistant: You: \n  Three.{line}"));
    }

    /// <summary>
    /// The framework ends its opening with an empty row, and the first event takes that one's place, so never two stand
    /// above it. With no empty row there, nothing of the opening goes.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void TheFirstEvent_HasOneEmptyRowAboveIt(bool endsEmpty)
    {
        var (opening, back) = endsEmpty ? ("Opening.\n\n", "\e[1A\r\e[0J") : ("Opening.\n", "");
        var line = Environment.NewLine;
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: false, () => 80, TimeProvider.System);
        var slip = "";
        var show = painter.Draw(given =>
        {
            slip = given;
            return _ => true;
        });
        foreach (var piece in (string[])[opening, "\r\e[0J", "You: "]) painter.Write(piece);

        show("18:00  One.");
        foreach (var piece in (string[])["\r\e[0J", $"* {slip}\n"]) painter.Write(piece);

        Assert.That(screen.ToString(),
            Is.EqualTo($"{opening}\r\e[0JYou: \r\e[0J{back}{line}● 18:00  One.{line}"));
    }

    /// <summary>"You:" has the approved green, and no other word or code is touched or held back.</summary>
    [Test]
    public void AllElse_GoesThrough()
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: true, () => 80, TimeProvider.System);

        foreach (var piece in (string[])["\e[36m", "You: ", "\e[0m", "* ~123456~\n", "* milk\n", "\e[36m", "Tool"])
            painter.Write(piece);

        Assert.That(screen.ToString(),
            Is.EqualTo("\e[1;38;2;127;224;168mYou: \e[0m* ~123456~\n* milk\n\e[36mTool"));
    }
}
