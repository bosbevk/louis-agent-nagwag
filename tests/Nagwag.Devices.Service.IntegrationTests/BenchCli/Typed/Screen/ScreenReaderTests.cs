using Nagwag.Bench.Checks.Typed.Screen;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed.Screen;

/// <summary>
/// The command line's screen is read where a person would read it, held on text kept from a real run.
/// </summary>
[Category("Integration")]
public class ScreenReaderTests
{
    /// <summary>How the program asks for the next line, on a line of its own that doesn't end.</summary>
    private const string Prompt = "You: ";

    /// <summary>How a question ends. The program writes neither what a person types there nor their Enter.</summary>
    private const string Answers = "? [y] yes, [n] no: ";

    /// <summary>A pan the program says it runs.</summary>
    private const string Ran = "  > eye_camera_set_pan degrees=0";

    /// <summary>A whole turn, from after the typed line to the next prompt, with one question in it.</summary>
    private const string OneQuestion = $"""

        Orbi: I need to see where it faces first. {Prompt}is not a prompt here.

          > eye_camera_capture_frame
            done: <outside-text kind="tool-result" name="eye_camera_capture_frame" boundary="0f">
        The camera faces pan -17.
          ? Run eye_camera_set_pan degrees=-27{Answers}  > eye_camera_set_pan degrees=-27
            refused: the reach is -35 to 35
        The camera now faces pan -27.

        {Prompt}
        """;

    /// <summary>Two questions, the second right after the answer to the first, as two orders in one line do.</summary>
    private const string TwoQuestions = $"""

        Orbi:   ? Run eye_camera_set_pan degrees=0{Answers}  ? Run eye_camera_set_tilt degrees=0{Answers}{Ran}
          > eye_camera_set_tilt degrees=0
        Both done.

        {Prompt}
        """;

    /// <summary>A prompt with nothing before it ends the reading, and nothing was asked.</summary>
    [Test]
    public async Task APrompt_EndsTheTurn()
    {
        var turn = await ReadAsync($"=== Louis Agent CLI ===\r\n\r\n{Prompt}");

        Assert.Multiple(() =>
        {
            Assert.That(turn.Text, Is.EqualTo("=== Louis Agent CLI ===\n\n"));
            Assert.That(turn.Asked, Is.Empty);
            Assert.That(turn.HasEnded, Is.False);
        });
    }

    /// <summary>A question is handed over with its call, and the reading goes on after it to the prompt.</summary>
    [Test]
    public async Task AQuestion_IsHandedOver_AndTheReadingGoesOn()
    {
        List<string> answered = [];

        var turn = await ReadAsync(OneQuestion, answered);

        Assert.Multiple(() =>
        {
            Assert.That(answered, Is.EqualTo(new[] { "eye_camera_set_pan degrees=-27" }));
            Assert.That(turn.Asked, Is.EqualTo(answered));
            Assert.That(turn.Tools, Is.EqualTo(new[] { "eye_camera_capture_frame", "eye_camera_set_pan" }));
            Assert.That(turn.Text, Does.EndWith("The camera now faces pan -27.\n\n"));
        });
    }

    /// <summary>Two questions that come one after the other are two calls, each with its own angle.</summary>
    [Test]
    public async Task TwoQuestionsAtOnce_AreTwoCalls()
    {
        List<string> answered = [];

        var turn = await ReadAsync(TwoQuestions, answered);

        Assert.Multiple(() =>
        {
            Assert.That(answered,
                Is.EqualTo(new[] { "eye_camera_set_pan degrees=0", "eye_camera_set_tilt degrees=0" }));
            Assert.That(turn.Tools, Is.EqualTo(new[] { "eye_camera_set_pan", "eye_camera_set_tilt" }));
        });
    }

    /// <summary>
    /// The question about a reading beside a turn offers one answer more, and is handed over just the same.
    /// </summary>
    [Test]
    public async Task AReadingsQuestionBesideATurns_IsHandedOverToo()
    {
        const string reading = "  ? Run eye_motion_get_presence ? [y] yes, [a] yes for this chat, [n] no: ";
        List<string> answered = [];

        await ReadAsync($"\nOrbi: {reading}  ? Run speak a=1{Answers}", answered);

        Assert.That(answered, Is.EqualTo(new[] { "eye_motion_get_presence", "speak a=1" }));
    }

    /// <summary>Colours in the middle of a prompt, a question or a word hide none of them.</summary>
    [Test]
    public async Task ColourCodes_AreNotRead()
    {
        const string coloured =
            $"\nOrbi: \e[90mHm\e[0mm.\n  ? Run \e[1;33mspeak a=1\e[0m{Answers}\e[90m  > speak a=1\n\nYou\e[0m: ";
        List<string> answered = [];

        var turn = await ReadAsync(coloured, answered);

        Assert.Multiple(() =>
        {
            Assert.That(answered, Is.EqualTo(new[] { "speak a=1" }));
            Assert.That(turn.Words, Does.Contain("Hmm."));
            Assert.That(turn.Tools, Is.EqualTo(new[] { "speak" }));
            Assert.That(turn.HasEnded, Is.False);
        });
    }

    /// <summary>
    /// The words are the model's own. The question, the call and the call's result are the program's, whatever word
    /// the result starts with.
    /// </summary>
    [Test]
    public async Task TheWords_LeaveOutWhatTheProgramWritesAboutACall()
    {
        var turn = await ReadAsync(OneQuestion);

        Assert.Multiple(() =>
        {
            Assert.That(turn.Words, Does.Contain("The camera faces pan -17."));
            Assert.That(turn.Words, Does.Contain("The camera now faces pan -27."));
            Assert.That(turn.Words, Does.Not.Contain("degrees="));
            Assert.That(turn.Words, Does.Not.Contain("-35 to 35"));
            Assert.That(turn.Words, Does.Not.Contain("outside-text"));
        });
    }

    /// <summary>
    /// With several calls open at once a result also names its call, and one that never ran says so in two words or
    /// three. None of it is the model's, or an angle the Eye told would count as one the model said.
    /// </summary>
    [TestCase("    done, eye_camera_set_pan degrees=10: The camera now faces pan 10.")]
    [TestCase("    refused, eye_camera_set_tilt degrees=10: you said no")]
    [TestCase("    failed: The camera can't turn its pan to 10 degrees.")]
    [TestCase("    not run: you didn't answer every question about 10")]
    [TestCase("    may have run, eye_camera_set_pan degrees=10: it stopped before its answer came.")]
    public async Task AResult_IsNeverTheModelsWords(string result)
    {
        var turn = await ReadAsync($"\nOrbi: Both asked.\n{result}\nIt is done.\n\n{Prompt}");

        Assert.That(turn.Words, Is.EqualTo("Both asked.\nIt is done."));
    }

    /// <summary>What the model itself wrote further in is its own, whatever stands before a colon in it.</summary>
    [TestCase("    I turned it, and now: it faces 10.")]
    [TestCase("    done with that, so here it is: it faces 10.")]
    public async Task TheModelsOwnLine_StaysItsOwn(string line)
    {
        var turn = await ReadAsync($"\nOrbi: Look.\n{line}\n\n{Prompt}");

        Assert.That(turn.Words, Does.Contain("it faces 10."));
    }

    /// <summary>A program that closes its screen has ended, and what it wrote is kept.</summary>
    [Test]
    public async Task AClosedScreen_HasEnded()
    {
        var turn = await ReadAsync("\nOrbi: Good");

        Assert.Multiple(() =>
        {
            Assert.That(turn.HasEnded, Is.True);
            Assert.That(turn.Text, Is.EqualTo("\nOrbi: Good"));
        });
    }

    /// <summary>
    /// A turn the chat broke off, with an error or in its own plain sentence, is told from one in which the model only
    /// writes about that.
    /// </summary>
    [TestCase($"\nOrbi: \nError: Status Code: Unauthorized\n\n\n{Prompt}", true)]
    [TestCase($"\nOrbi: Error: that is what it said.\n\n{Prompt}", false)]
    [TestCase($"\nOrbi: I couldn't reach my AI, so I can't answer now.\n\n{Prompt}", true)]
    [TestCase($"\nOrbi: I couldn't reach my AI, so I can't answer now. The watch goes on.\n\n{Prompt}", true)]
    [TestCase($"\nOrbi: Let me look.\n\nI couldn't reach my AI, so I can't answer now.\n\n{Prompt}", true)]
    [TestCase($"\nOrbi: I couldn't reach my AI earlier, but it is fine now.\n\n{Prompt}", false)]
    public async Task ATurnThatBrokeOff_IsKnown(string screen, bool failed) =>
        Assert.That((await ReadAsync(screen)).HasFailed, Is.EqualTo(failed));

    /// <summary>
    /// The watch may say what a sensor noticed before the reply to a typed line, or in the middle of it. It is a reply
    /// all the same, and the time in that line is no angle the model said.
    /// </summary>
    [TestCase("pan to 5", "* 13:41:18  The radar noticed something\n\nOrbi: I turned.\n\n")]
    [TestCase("pan to 5",
        "\n* 13:41:18  The radar noticed something\n* 13:41:19  The heat sensor did too\n\nOrbi: I turned.\n\n")]
    [TestCase("pan to 5", "\nOrbi: I turned.\n* 13:41:18  The radar noticed something\n\n")]
    [TestCase("/usage", "* 13:41:18  The radar noticed something\n\nI turned.\n\n")]
    public async Task ASensorsLine_IsNoPartOfTheReply(string typed, string screen)
    {
        var turn = await ReadAsync($"{screen}{Prompt}");

        Assert.That(turn.IsReplyTo(typed), Is.True);
        Assert.That(turn.Words, Is.EqualTo("I turned."));
    }

    /// <summary>
    /// The rest of an earlier turn is no reply, and neither is a sensor's line alone or a list the model wrote.
    /// </summary>
    [TestCase("pan to 5", "is not a prompt here.\n\nOrbi: I turned.\n\n")]
    [TestCase("pan to 5", "* 13:41:18  The radar noticed something\nis not a prompt here.\n\nOrbi: I turned.\n\n")]
    [TestCase("pan to 5", "* 13:41:18  The radar noticed something\n\n")]
    [TestCase("/usage", "* 13:41:18  The radar noticed something\n\n")]
    [TestCase("pan to 5", "* 13 things\n\nOrbi: I turned.\n\n")]
    [TestCase("pan to 5", "* 13:41 is when I turned\n\nOrbi: I turned.\n\n")]
    public async Task WhatIsLeftOfAnotherTurn_IsNoReply(string typed, string screen) =>
        Assert.That((await ReadAsync($"{screen}{Prompt}")).IsReplyTo(typed), Is.False);

    /// <summary>
    /// The program starts its question at the start of a line, or right after the word that announces the reply. One in
    /// the middle of the model's own words is none, so nothing is typed at it.
    /// </summary>
    [Test]
    public async Task AQuestionInsideASentence_IsNone()
    {
        var turn = await ReadAsync($"\nOrbi: It would ask   ? Run speak a=1{Answers}and wait.\n\n{Prompt}");

        Assert.That(turn.Asked, Is.Empty);
    }

    /// <summary>
    /// After a typed line comes a reply, or the program's own answer to a command. What is left of an earlier reply is
    /// neither.
    /// </summary>
    [TestCase("pan to 5", "\nOrbi: Done.\n\n", true)]
    [TestCase("/usage", "\nSession usage: 2 requests\n\n", true)]
    [TestCase("pan to 5", " and then you wait.\n\n", false)]
    [TestCase("pan to 5", "\n\n", false)]
    [TestCase("pan to 5", "", false)]
    [TestCase("/usage", " and then you wait.\n\n", false)]
    [TestCase("/usage", "\n\n", false)]
    public void WhatFollowsALine_IsKnownForItsReply(string line, string shown, bool isReply) =>
        Assert.That(new ScreenTurn(shown, [], false).IsReplyTo(line), Is.EqualTo(isReply));

    /// <summary>A program that says nothing more is given up on, though the reading itself never ends.</summary>
    [Test]
    public void ASilentScreen_IsGivenUp()
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var silent = new ScreenReader(new SilentReader());

        Assert.That(() => silent.ReadTurnAsync(_ => Task.CompletedTask, patience.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Reads this screen, keeping each call that was handed over.</summary>
    private static Task<ScreenTurn> ReadAsync(string screen, List<string>? answered = null)
    {
        var reader = new ScreenReader(new StringReader(screen));
        return reader.ReadTurnAsync(call =>
        {
            answered?.Add(call);
            return Task.CompletedTask;
        }, CancellationToken.None);
    }

    /// <summary>What a program that hangs writes: nothing, whatever the reading is told.</summary>
    private sealed class SilentReader : TextReader
    {
        /// <inheritdoc />
        public override ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default) =>
            new(new TaskCompletionSource<int>().Task);

        /// <summary>Has nothing for whoever reads it all at once either.</summary>
        public override string ReadToEnd() => "";
    }
}
