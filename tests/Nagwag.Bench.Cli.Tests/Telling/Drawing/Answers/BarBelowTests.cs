using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>
/// The bar stands on the window's last row while a chat goes on above it. Our lines and the bar never wipe each other
/// away, and the chat has the rows it has without one.
/// </summary>
public sealed class BarBelowTests
{
    private const string Spent = "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)";

    private static readonly ChatText Somebody = new("21:05:14  Somebody is there.") { Leaves = WhoIsThere.Somebody };

    /// <summary>One empty row stands between two events and over "You:", and the bar on the last row, once.</summary>
    [Test]
    public void Events_StandOverYou_AndTheBarOnTheLastRow()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Show(Somebody);
        chat.Show(Somebody with { Words = "21:05:20  They are gone.", Leaves = WhoIsThere.Nobody });

        Assert.That(chat.Rows, Does.EndWith("\n● 21:05:14  Somebody is there.\n\n● 21:05:20  They are gone.\n\nYou: "));
        Assert.That(chat.Raw, Does.Contain($"\e[38;2;143;137;184m{Spent}"));
        AssertOneBar(chat);
    }

    /// <summary>However often the sign turns, it stays right under the question, and the bar where it is.</summary>
    [Test]
    public void TheTurningSign_KeepsItsRow_AndTheBar()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Type("who?");
        for (var turn = 0; turn < 3; turn++) chat.Wait();
        chat.Wait(isOver: false);

        Assert.That(chat.Rows, Is.EqualTo("You: who?\nOrbi: ⠋ Thinking"));
        AssertOneBar(chat);

        // The framework takes its sign away before it writes on.
        chat.Write("\r", "\e[0J");
        chat.Answer("Nobody.\n");
        chat.End("turn: 1 request");

        Assert.That(chat.Rows, Is.EqualTo("You: who?\nOrbi: Nobody.\n\nYou: "));
        AssertOneBar(chat);
    }

    /// <summary>A warning that is due while the AI still thinks stands over the sign.</summary>
    [Test]
    public void AWarning_ComesOverTheSign()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Type("who?");
        chat.Wait(isOver: false);
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(10));
        chat.Wait(isOver: false);

        Assert.That(chat.Rows, Is.EqualTo("You: who?\n\n● 21:05:14  Somebody is there.\n\nOrbi: ⠋ Thinking"));
        AssertOneBar(chat);
    }

    /// <summary>In a low window the same chat scrolls away with the same rows as without a bar.</summary>
    [Test]
    public void AChatThatScrolls_HasTheRowsOfOneWithoutABar()
    {
        using var with = new WrittenChat(height: 7) { Bar = Spent };
        using var without = new WrittenChat(height: 7);
        foreach (var chat in new[] { with, without })
        {
            chat.Ask();
            for (var round = 0; round < 5; round++)
            {
                chat.Type($"who {round}?");
                chat.Wait(isOver: false);
                chat.Wait();
                chat.Answer($"Nobody {round}.\n");
                chat.End("turn: 1 request");
                chat.Show(Somebody);
            }
        }

        Assert.That(with.Rows, Is.EqualTo(without.Rows));
        AssertOneBar(with);
    }

    /// <summary>The bar is the window's last row, and stands nowhere else, scrolled away rows included.</summary>
    private static void AssertOneBar(WrittenChat chat) =>
        Assert.That((chat.Window.LastRow, chat.Window.All.Split(Spent).Length), Is.EqualTo((Spent, 2)));
}
