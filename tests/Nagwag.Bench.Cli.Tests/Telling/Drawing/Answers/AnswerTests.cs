using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>
/// What a person reads while the AI answers: their line and "Orbi:" are one block, and an event is another.
/// </summary>
public sealed class AnswerTests
{
    private const string Cost = "turn: 1 request";

    private static readonly ChatText Noticed = new("21:05:12 The motion sensor noticed something.")
    {
        Voice = ChatVoice.Sensor,
        NoticedAt = DateTimeOffset.UnixEpoch
    };

    private static readonly ChatText Somebody = new("21:05:14  Somebody is there.") { Leaves = WhoIsThere.Somebody };

    /// <summary>
    /// The answer stands right under the question, and goes on under its own words however the model cuts them. What it
    /// cost isn't there.
    /// </summary>
    [Test]
    public void AnAnswer_StandsUnderTheQuestion()
    {
        using var chat = new WrittenChat(width: 40);
        chat.Ask();
        chat.Type("what does the man carry?");
        chat.Wait();
        chat.Answer("A bag over his shou", "lder. I can't see his hands.", "\n\n", "He walks", " on.");
        chat.End(Cost);

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo(
            """
            You: what does the man carry?
            Orbi: A bag over his shoulder. I can't
                  see his hands.

                  He walks on.

            You:
            """.ReplaceLineEndings("\n")));
        Assert.That(chat.Raw, Does.Contain("\e[1;38;2;146;130;255mOrbi: \e[0m\e[38;2;255;255;255mA\e[0m"));
    }

    /// <summary>The marks for bold go out, however the model cuts its words, and the list stays a list.</summary>
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(200)]
    public void MarksForBold_AreLeftOut(int letters)
    {
        const string said = "Two came:\n- **Person in a blue shirt:** walked by.\n- ***Black dog***, 2 ** 3 * 4.\n";
        using var chat = new WrittenChat(width: 60);
        chat.Ask();
        chat.Type("what happened today");
        chat.Answer([.. said.Chunk(letters).Select(piece => new string(piece))]);

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo(
            """
            You: what happened today
            Orbi: Two came:
                  - Person in a blue shirt: walked by.
                  - Black dog, 2 ** 3 * 4.
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>Every other mark of Markdown goes out too, and what only looks like one stays.</summary>
    [TestCase("# Today\nA man came.", "Today\n      A man came.")]
    [TestCase("### **Today**\nA man came.", "Today\n      A man came.")]
    [TestCase("He holds a `crowbar`.", "He holds a crowbar.")]
    [TestCase("```text\nA man came.\n```", "A man came.")]
    [TestCase("One came.\n\n---\n\nHe left.", "One came.\n\n      He left.")]
    [TestCase("It was a *black dog*, _not_ a cat.", "It was a black dog, not a cat.")]
    [TestCase("* One man\n* One dog", "* One man\n      * One dog")]
    [TestCase("Camera #2 kept what_it_saw.json, 2 * 3 - 4.", "Camera #2 kept what_it_saw.json, 2 * 3 - 4.")]
    [TestCase("He is number # 2.", "He is number # 2.")]
    public void OtherMarks_AreLeftOut(string said, string shown)
    {
        foreach (var letters in (int[])[1, 3, 200])
        {
            using var chat = new WrittenChat(width: 60);
            chat.Ask();
            chat.Type("what happened today");
            chat.Answer([.. $"{said}\n".Chunk(letters).Select(piece => new string(piece))]);

            Assert.That(chat.Rows.TrimEnd(), Is.EqualTo($"You: what happened today\nOrbi: {shown}"),
                $"in pieces of {letters}");
        }
    }

    /// <summary>A sentence with such marks still ends where it ends, so an event comes after it.</summary>
    [Test]
    public void AnEvent_ComesAfterABoldSentence()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Answer("**A man came.** He ");
        chat.Show("21:05:22  It is quiet again.");
        chat.Clock.Advance(TimeSpan.FromSeconds(15));
        chat.Answer("**left.**\n");

        Assert.That(chat.Rows,
            Does.Contain("Orbi: A man came.\n\n").And.Contain("Orbi: He left.").And.Not.Contain("*"));
    }

    /// <summary>What a tool is called, was given and answered is for the log, also where the window cuts it.</summary>
    [Test]
    public void ALineAboutATool_IsLeftOut()
    {
        using var chat = new WrittenChat(width: 30);
        chat.Ask();
        chat.Type("show the man");
        chat.TellTool("  > ShowPhoto which=the new", $"{Environment.NewLine}      est one");
        chat.TellTool("    done", ": Shown.", "\e[36m");
        chat.Answer("Here he is.\n");

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo("You: show the man\nOrbi: Here he is."));
    }

    /// <summary>A look-up between two sentences leaves the words alone, and its JSON never shows.</summary>
    [Test]
    public void ALookUpBetweenSentences_LeavesTheWords()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who was here?");
        chat.Answer("Let me look.\n");
        chat.TellTool("  > FindEvents", " {\"day\":\"today\"}");
        chat.Wait();
        chat.TellTool("    failed", ": {\"fault\":1}", "\e[33m");
        chat.Answer("  - A man at 07:29.\n");

        Assert.That(chat.Rows, Does.Contain("Let me look.").And.Contain("- A man at 07:29.")
            .And.Not.Contain("FindEvents").And.Not.Contain("fault").And.Not.Contain("today"));
    }

    /// <summary>The names over thinking and answer are left out, since the colours tell the two apart.</summary>
    [Test]
    public void Thinking_IsDim_WithNoNameOverIt()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Write("\e[36m", "Thinking\n", "\e[0m", "\e[90m", "Let me see.", "\e[0m", "\n", "\n", "\e[36m", "Answer\n");
        chat.Write("\e[0m", "A man.", "\n");

        Assert.That(chat.Rows, Is.EqualTo("You: who?\nOrbi: Let me see.\n\n      A man.\n"));
        Assert.That(chat.Raw, Does.Contain("\e[38;2;143;137;184mLet\e[0m"));
    }

    /// <summary>What a sensor noticed waits for the end of the answer, and is a block between it and "You:".</summary>
    [Test]
    public void AnEvent_WaitsForTheEndOfTheAnswer()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Answer("Nobody.\n");
        chat.Show(Noticed);
        chat.Clock.Advance(TimeSpan.FromSeconds(13));

        Assert.That(chat.Rows, Is.EqualTo("You: who?\nOrbi: Nobody.\n"));
        chat.End(Cost);

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo(
            """
            You: who?
            Orbi: Nobody.

            ● 21:05:12  The motion sensor noticed something

            You:
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>Its words can be changed for as long as it waits, and no longer.</summary>
    [Test]
    public void AnEventThatWaits_TakesNewWords()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        var replace = chat.Show("One.")!;

        Assert.That(replace("Two."), Is.True);
        chat.End(Cost);

        Assert.That(replace("Three."), Is.False);
        Assert.That(chat.Rows, Is.EqualTo("You: who?\n\n  Two.\n\nYou: "));
    }

    /// <summary>
    /// A person who is there comes in the middle of a long answer after five seconds, with what the sensor noticed
    /// before it. What comes after them waits.
    /// </summary>
    [Test]
    public void SomebodyWhoIsThere_ComesInTheMiddle()
    {
        using var chat = new WrittenChat(width: 40);
        chat.Ask();
        chat.Type("tell me all");
        chat.Answer("A man in jeans walked by at nine. ");
        chat.Show(Noticed);
        chat.Show(Somebody);
        chat.Show("Later.");
        chat.Clock.Advance(TimeSpan.FromSeconds(4.9));
        Assert.That(chat.Rows, Does.Not.Contain("Somebody"));

        chat.Clock.Advance(TimeSpan.FromSeconds(0.1));
        chat.Answer(" A woman went by at ten.");
        chat.End(Cost);

        Assert.That(chat.Rows.TrimEnd(), Is.EqualTo(
            """
            You: tell me all
            Orbi: A man in jeans walked by at nine.

            ● 21:05:12  The motion sensor noticed
                        something

            ● 21:05:14  Somebody is there.

            Orbi: A woman went by at ten.

              Later.

            You:
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>
    /// A model that stops in the middle of a sentence holds nobody back, and neither does one that hasn't said a word.
    /// </summary>
    [TestCase("A man in", "\nOrbi: A man")]
    [TestCase("", "")]
    public void AModelThatStops_HoldsNobodyBack(string said, string shown)
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        if (said.Length == 0) chat.Wait(isOver: false);
        else chat.Answer(said);
        chat.Show(Somebody);

        chat.Clock.Advance(TimeSpan.FromSeconds(5));

        Assert.That(chat.Rows, Is.EqualTo($"You: who?\n\n● 21:05:14  Somebody is there.\n{shown}"));
        if (said.Length == 0) chat.Write("\r", "\e[0J");
        chat.Answer(" jeans.\n");
        Assert.That(chat.Rows, Does.Match("Somebody is there\\.\n\nOrbi: (A man in)? *jeans\\.\n$"));
    }

    /// <summary>
    /// Words that hang under their photo's lines have the photo's time instead once an answer stands between them.
    /// </summary>
    [Test]
    public void WordsCutOffFromTheirPhoto_HaveItsTime()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Show(Noticed);
        chat.Type("who?");
        chat.Answer("Nobody.");
        chat.Show(new ChatText("A man walks by.")
        {
            Hangs = true,
            Alone = "21:05:13  A man walks by."
        });
        chat.End(Cost);

        Assert.That(chat.Rows, Does.Contain("Orbi: Nobody.\n\n● 21:05:13  A man walks by.\n\nYou: "));
    }

    /// <summary>
    /// A question of the chat's own is left as it is until it has its answer, since the framework counts its rows.
    /// </summary>
    [Test]
    public void AnOpenQuestion_IsLeftAsItIs()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("turn left");
        chat.Answer("I'll turn.", Environment.NewLine);
        chat.Write("\e[33m╭─╮\e[0m\r\n", "  pan? [y] yes: ", "y");
        chat.Show(Somebody);
        chat.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.That(chat.Rows, Is.EqualTo("You: turn left\nOrbi: I'll turn.\n╭─╮\n  pan? [y] yes: y"));

        chat.Write(Environment.NewLine);
        chat.Painter.EndQuestion();
        chat.Answer("It turned.\n");

        Assert.That(chat.Rows, Does.EndWith("yes: y\n\n● 21:05:14  Somebody is there.\n\nOrbi: It turned.\n"));
    }

    /// <summary>What still waits as the chat closes is written, not lost.</summary>
    [Test]
    public void AChatThatCloses_ShowsWhatWaited()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Type("who?");
        chat.Answer("A man");
        chat.Show(Noticed);

        chat.Painter.WriteWaiting();

        Assert.That(chat.Rows, Is.EqualTo(
            "You: who?\nOrbi: A man\n\n● 21:05:12  The motion sensor noticed something\n"));
    }

    /// <summary>A line that turned out not to be for the AI holds nothing back any longer.</summary>
    [Test]
    public void ALineTheAiNeverGets_LetsEventsGo()
    {
        using var chat = new WrittenChat();
        chat.Ask();
        chat.Painter.BeginAnswer();
        chat.Show("The Eye is away.");
        Assert.That(chat.Rows, Does.Not.Contain("away"));

        chat.Painter.LeaveAnswer();
        chat.Ask();

        Assert.That(chat.Rows, Does.Contain("The Eye is away."));
    }

    /// <summary>A screen without colour, or a file, gets the name and nothing else of this.</summary>
    [TestCase(null, "\nOrbi: ")]
    [TestCase(60, "Orbi: ")]
    public void APlainScreen_HasTheNameToo(int? width, string expected)
    {
        using var screen = new StringWriter();
        using var painter = new ChatPainter(screen, hasColour: false, () => width, TimeProvider.System);

        painter.Write("\nAssistant: ");
        painter.Write("Two  words\nAssistant: x");

        Assert.That(screen.ToString().ReplaceLineEndings("\n"),
            Is.EqualTo($"{expected}Two  words\nAssistant: x"));
    }
}
