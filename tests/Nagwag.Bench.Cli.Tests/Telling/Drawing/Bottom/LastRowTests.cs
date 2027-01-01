using Nagwag.Bench.Cli.Telling.Drawing.Bottom;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Bottom;

/// <summary>The line stands on the window's last row, once, and costs the chat none of its rows.</summary>
public sealed class LastRowTests
{
    private const string Bar = "Spent: R0,05";

    /// <summary>In a window that isn't full it stands far under the chat, and the person types on there.</summary>
    [Test]
    public void AnEmptyWindow_HasItOnItsLastRow()
    {
        using var window = new PretendWindow(40, 8);
        using var row = Open(window);
        row.Write("You: ");
        row.Write("who");

        Assert.Multiple(() =>
        {
            Assert.That(window.LastRow, Is.EqualTo(Bar));
            Assert.That(window.All, Is.EqualTo($"You: who{new string('\n', 7)}{Bar}"));
            Assert.That(window.ToCursor, Is.EqualTo("You: who"));
        });
    }

    /// <summary>A chat longer than the window scrolls away whole, with no old line in between.</summary>
    [Test]
    public void AFullWindow_LosesNoRow_AndKeepsNoOldLine()
    {
        using var window = new PretendWindow(40, 6);
        using var row = Open(window);
        var said = Enumerable.Range(1, 30).Select(number => $"line {number}").ToArray();
        foreach (var line in said)
        {
            row.Write(line);
            row.Write("\r\n");
        }

        row.Write("You: ");

        Assert.That(window.All, Is.EqualTo($"{string.Join('\n', said)}\nYou: \n{Bar}"));
    }

    /// <summary>Many rows in one write scroll as one by one.</summary>
    [Test]
    public void ManyRowsAtOnce_LoseNone()
    {
        using var window = new PretendWindow(40, 4);
        using var row = Open(window);
        row.Write("a\r\nb\r\nc\r\nd\r\ne\r\nf");

        Assert.That(window.All, Is.EqualTo($"a\nb\nc\nd\ne\nf\n{Bar}"));
    }

    /// <summary>A taller, lower, wider or narrower window has it on its own last row, and nowhere else.</summary>
    [TestCase(40, 12)]
    [TestCase(40, 5)]
    [TestCase(60, 8)]
    [TestCase(20, 8)]
    public void AnotherSize_MovesIt(int width, int height)
    {
        using var window = new PretendWindow(40, 8);
        using var row = Open(window);
        row.Write("one\r\ntwo\r\n");
        window.Resize(width, height);
        row.Write("three");

        Assert.Multiple(() =>
        {
            Assert.That(window.LastRow, Is.EqualTo(Bar));
            Assert.That(window.All.Split(Bar), Has.Length.EqualTo(2));
            Assert.That(window.ToCursor, Is.EqualTo("one\ntwo\nthree"));
        });
    }

    /// <summary>With the cursor moved up into a long line, the rows under it stay, also in another window.</summary>
    [Test]
    public void TypedRowsUnderTheCursor_Stay()
    {
        using var window = new PretendWindow(40, 8);
        using var row = Open(window);
        row.Write("You: a long\r\nline of\r\nthree");
        row.Write("\r\e[2A");
        window.Resize(40, 10);
        row.Write("You:");

        Assert.That(window.All, Does.StartWith("You: a long\nline of\nthree\n"));
    }

    /// <summary>A window with no row or no room to spare has none of it, and the chat goes on.</summary>
    [TestCase(40, 2)]
    [TestCase(12, 8)]
    public void ATinyWindow_GoesWithout(int width, int height)
    {
        using var window = new PretendWindow(width, height);
        using var row = Open(window);
        row.Write("You: ");

        Assert.That((window.Raw, row.Taken), Is.EqualTo(("You: ", 0)));
    }

    /// <summary>A file gets not one code, and is told that it has no place.</summary>
    [Test]
    public void AFile_GetsWhatIsWritten_AndNoCode()
    {
        using var file = new StringWriter();
        using var row = new LastRow(file, () => null);
        var isSet = row.TrySet(Bar);
        row.Write("one\r\n");

        Assert.That((isSet, file.ToString()), Is.EqualTo((false, "one\r\n")));
    }

    /// <summary>Hidden it is gone at once and stays away, until it is shown again.</summary>
    [Test]
    public void Hidden_LeavesTheWindowAsTheChatLeftIt()
    {
        using var window = new PretendWindow(40, 8);
        using var row = Open(window);
        row.Write("You: ");
        row.Hide();
        row.TrySet("Spent: R9");
        row.Write("bye");
        var hidden = window.All.TrimEnd('\n');
        row.Show();

        Assert.That((hidden, window.LastRow), Is.EqualTo(("You: bye", "Spent: R9")));
    }

    /// <summary>An empty text ends it, and what would drive the terminal is written as its code.</summary>
    [Test]
    public void AnEmptyText_EndsIt_AndACodeInItIsText()
    {
        using var window = new PretendWindow(40, 8);
        using var row = Open(window);
        row.TrySet("lost \e[2J");
        var shown = window.LastRow;
        row.TrySet("");

        Assert.Multiple(() =>
        {
            Assert.That(shown, Does.StartWith("lost ").And.EndWith("[2J"));
            Assert.That(window.All.Trim('\n'), Is.Empty);
        });
    }

    /// <summary>A row with the line on it, in this window.</summary>
    private static LastRow Open(PretendWindow window)
    {
        var row = new LastRow(window, () => window.Size);
        row.TrySet(Bar);
        return row;
    }
}
