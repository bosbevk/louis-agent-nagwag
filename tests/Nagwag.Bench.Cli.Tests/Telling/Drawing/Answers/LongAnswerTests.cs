using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>News that warns of nothing waits fifteen seconds at most, however long the AI takes to answer.</summary>
public sealed class LongAnswerTests
{
    private const string Gone = "21:05:12  They are gone. I didn't see which way they went.";

    private static readonly ChatText Somebody = new("21:05:26  Somebody is there.") { Leaves = WhoIsThere.Somebody };

    /// <summary>A model that says nothing at all holds no news back, and what came first stands first.</summary>
    [Test]
    public void AModelThatNeverAnswers_HoldsNoNewsBack()
    {
        using var chat = Ask();
        chat.Wait(isOver: false);
        chat.Show(Gone);
        chat.Clock.Advance(TimeSpan.FromSeconds(10));
        chat.Show("21:05:22  It is quiet again.");
        Assert.That(chat.Rows, Does.Not.Contain("gone"));

        chat.Clock.Advance(TimeSpan.FromSeconds(5));

        Assert.That(chat.Rows, Does.Contain($"{Gone}\n\n● 21:05:22  It is quiet again.\n"));
    }

    /// <summary>Each waits by its own time, so one that comes after the first were shown waits as long again.</summary>
    [Test]
    public void TheNextNews_WaitsByItsOwnTime()
    {
        using var chat = Ask();
        chat.Show(Gone);
        chat.Clock.Advance(TimeSpan.FromSeconds(15));
        chat.Show("21:05:27  It is quiet again.");

        chat.Clock.Advance(TimeSpan.FromSeconds(13));
        Assert.That(chat.Rows, Does.Contain("gone").And.Not.Contain("quiet"));

        chat.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(chat.Rows, Does.Contain("quiet"));
    }

    /// <summary>The sentence that was half written is taken back, and stands whole after the news.</summary>
    [Test]
    public void AHalfWrittenSentence_ComesWholeAfterTheNews()
    {
        using var chat = Ask();
        chat.Answer("Nobody now. A man in ");
        chat.Show(Gone);
        chat.Clock.Advance(TimeSpan.FromSeconds(15));
        chat.Answer("jeans walked by.\n");

        Assert.That(chat.Rows,
            Is.EqualTo($"You: who?\nOrbi: Nobody now.\n\n● {Gone}\n\nOrbi: A man in jeans walked by.\n"));
    }

    /// <summary>A sentence that can't be taken back is cut once the fifteen seconds are over, and not before.</summary>
    [Test]
    public void ASentenceThatCantBeTakenBack_IsCutAtFifteenSeconds()
    {
        using var chat = new WrittenChat(width: 20, height: 2);
        chat.Ask();
        chat.Type("who?");
        chat.Answer("one two three four five six seven eight ");
        chat.Show("News.");

        chat.Clock.Advance(TimeSpan.FromSeconds(14.9));
        Assert.That(chat.Rows, Does.Not.Contain("News."));

        chat.Clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.That(chat.Rows, Does.Contain("News."));
    }

    /// <summary>A warning comes after its own five seconds, though older news has more time left.</summary>
    [Test]
    public void AWarningAfterOlderNews_KeepsItsFiveSeconds()
    {
        using var chat = Ask();
        chat.Show(Gone);
        chat.Clock.Advance(TimeSpan.FromSeconds(6));
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(4.9));
        Assert.That(chat.Rows, Does.Not.Contain("gone"));

        chat.Clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.That(chat.Rows, Does.Contain($"{Gone}\n\n● 21:05:26  Somebody is there.\n"));
    }

    /// <summary>What RF-DETR found a moment ago still waits for the Looking agent when older news goes.</summary>
    [Test]
    public void AFreshFinding_StaysBehindForTheLookingAgent()
    {
        using var chat = Ask();
        chat.Show(Gone);
        chat.Clock.Advance(TimeSpan.FromSeconds(13));
        chat.Show(Somebody with { HasMore = true });

        chat.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(chat.Rows, Does.Contain("gone").And.Not.Contain("Somebody"));

        chat.Clock.Advance(TimeSpan.FromSeconds(4));
        Assert.That(chat.Rows, Does.Contain("Somebody"));
    }

    /// <summary>A chat in which the person's line is with the AI.</summary>
    private static WrittenChat Ask()
    {
        var chat = new WrittenChat(width: 90);
        chat.Ask();
        chat.Type("who?");
        return chat;
    }
}
