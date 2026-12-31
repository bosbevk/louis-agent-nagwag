using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>
/// An event that comes in the middle of an answer stands between two whole sentences, and is one block where it can be.
/// </summary>
public sealed class WholeSentenceTests
{
    private const string Finder = "├ RF-DETR         1 person";
    private const string Looking = "└ Looking agent   1 person";

    private static readonly ChatText Somebody = new("21:05:14  Somebody is there.") { Leaves = WhoIsThere.Somebody };

    /// <summary>The sentence it would have cut is taken back, over all its rows, and written again after it.</summary>
    [Test]
    public void AHalfWrittenSentence_ComesWholeAfterTheEvent()
    {
        using var chat = new WrittenChat(width: 32);
        chat.Ask();
        chat.Type("tell me all");
        chat.Answer("A man went by at nine. Nobody else came by this whole long eve");
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(5));
        chat.Answer("ning. That is all.\n");
        chat.End("turn: 1 request");

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo(
            """
            You: tell me all
            Orbi: A man went by at nine.

            ● 21:05:14  Somebody is there.

            Orbi: Nobody else came by this
                  whole long evening. That
                  is all.

            You:
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>A sentence that has ended stays where it is, and "e.g." or the number of a line ends none.</summary>
    [TestCase("He left. ", "Orbi: He left.\n", "")]
    [TestCase("Look e.g. at", "", "Orbi: Look e.g.")]
    [TestCase("1. A man", "", "Orbi: 1. A")]
    [TestCase("First.\n\nThen a", "Orbi: First.\n", "Orbi: Then")]
    public void OnlyWhatHasNotEnded_IsTakenBack(string said, string before, string after)
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Answer(said);
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(5));

        var gap = after.Length > 0 ? "\n" : "";
        Assert.That(chat.Rows,
            Is.EqualTo($"You: who?\n{before}\n● 21:05:14  Somebody is there.\n{gap}{after}"));
    }

    /// <summary>
    /// A sentence that began above the window can't be taken back, so the event comes at the end of a row, within the
    /// same six seconds.
    /// </summary>
    [Test]
    public void ASentenceTallerThanTheWindow_IsLeftAtTheEndOfARow()
    {
        using var chat = new WrittenChat(width: 20, height: 2);
        chat.Ask();
        chat.Type("who?");
        chat.Answer("one two three four five six seven eight ");
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(chat.Rows, Does.Not.Contain("Somebody"));

        chat.Answer("nine ten eleven. ");

        Assert.That(chat.Rows, Does.StartWith("You: who?\nOrbi: one two three\n      four five six\n"));
        Assert.That(chat.Rows, Does.Contain("Somebody"));
        Assert.That(chat.Rows.Split("one two").Length, Is.EqualTo(2), "nothing is written twice");
    }

    /// <summary>
    /// What RF-DETR found waits a second longer for the Looking agent, so both come as one block, and no longer.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void WhatRfDetrFound_WaitsForTheLookingAgent(bool comes)
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Answer("Nobody. ");
        chat.Show(new ChatText($"21:05:12 The motion sensor noticed something\n{Finder}")
        {
            Voice = ChatVoice.Sensor,
            HasMore = true,
            Leaves = WhoIsThere.Somebody
        });
        chat.Clock.Advance(TimeSpan.FromSeconds(5));
        Assert.That(chat.Rows, Does.Not.Contain("RF-DETR"));

        var looking = new ChatText(Looking)
        {
            Hangs = true,
            Leaves = WhoIsThere.Somebody
        };
        if (comes) chat.Show(looking);
        chat.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That(chat.Rows, Does.Contain("├ RF-DETR"));
        Assert.That(chat.Rows.Contains("1 person\n  └ Looking agent", StringComparison.Ordinal), Is.EqualTo(comes));
    }
}
