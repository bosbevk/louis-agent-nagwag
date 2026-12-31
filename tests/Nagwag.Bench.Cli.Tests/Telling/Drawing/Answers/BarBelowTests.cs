using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>
/// The framework's bar stands under what a person types and under the turning sign. Our lines and the bar never wipe
/// each other away, and it costs the chat no row.
/// </summary>
public sealed class BarBelowTests
{
    private const string Spent = "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)";

    private static readonly ChatText Somebody = new("21:05:14  Somebody is there.") { Leaves = WhoIsThere.Somebody };

    /// <summary>One empty row stands between two events and over "You:", and the bar is under it, once.</summary>
    [Test]
    public void Events_StandOverYou_AndTheBarUnderIt()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Show(Somebody);
        chat.Show(Somebody with { Words = "21:05:20  They are gone.", Leaves = WhoIsThere.Nobody });

        Assert.That(chat.Rows, Does.EndWith(
            $"\n● 21:05:14  Somebody is there.\n\n● 21:05:20  They are gone.\n\nYou: \n{Spent}"));
        Assert.That(chat.Raw, Does.Contain($"\e[38;2;143;137;184m{Spent}"));
    }

    /// <summary>However often the sign turns, it stays right under the question with the bar under it.</summary>
    [Test]
    public void TheTurningSign_KeepsItsRow_AndTheBar()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Type("who?");
        for (var turn = 0; turn < 3; turn++) chat.Wait(isOver: false);

        Assert.That(chat.Rows, Is.EqualTo($"You: who?\nOrbi: ⠋ Thinking\n{Spent}"));

        chat.Wait();
        chat.Answer("Nobody.\n");
        chat.End("turn: 1 request");

        Assert.That(chat.Rows, Is.EqualTo($"You: who?\nOrbi: Nobody.\n\nYou: \n{Spent}"));
    }

    /// <summary>A warning that is due while the AI still thinks stands over the sign and the bar.</summary>
    [Test]
    public void AWarning_ComesOverTheSign_AndTheBar()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Type("who?");
        chat.Wait(isOver: false);
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(10));
        chat.Wait(isOver: false);

        Assert.That(chat.Rows, Is.EqualTo(
            $"You: who?\n\n● 21:05:14  Somebody is there.\n\nOrbi: ⠋ Thinking\n{Spent}"));
    }

    /// <summary>One that falls due between two pieces of the sign and its bar waits until both stand.</summary>
    [Test]
    public void AWarning_NeverCutsTheBarInTwo()
    {
        using var chat = new WrittenChat { Bar = Spent };
        chat.Ask();
        chat.Type("who?");
        chat.Show(Somebody);
        chat.Write("\e[36m", "⠋", "\e[0m", " Thinking", Environment.NewLine, "\e[90m");
        chat.Clock.Advance(TimeSpan.FromSeconds(10));
        chat.Write(Spent, "\e[0m", "\r", "\e[1A", "\e[36m", "⠋", "\e[0m", " Thinking");
        chat.Wait(isOver: false);

        Assert.That(chat.Rows, Is.EqualTo(
            $"You: who?\n\n● 21:05:14  Somebody is there.\n\nOrbi: ⠋ Thinking\n{Spent}"));
    }
}
