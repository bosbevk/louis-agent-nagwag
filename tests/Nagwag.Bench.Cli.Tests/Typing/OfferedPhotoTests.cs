using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Typing;

/// <summary>
/// The words that open an offered photo, which never meet the yes to one of the chat's own questions, and when the chat
/// waits for a line, which is the only time the AI is woken.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class OfferedPhotoTests
{
    private static readonly HealthRead Eye = HealthRead.Unread(new TimeoutException());

    private readonly KeptAnswers _answers = new();

    /// <summary>The program opens the photo itself, so the word goes no further. With none it is just a line.</summary>
    [TestCase("show me", true, "", "show me")]
    [TestCase(" Show Me. ", true, "", "show me")]
    [TestCase("Wys my.", true, "", "show me")]
    [TestCase("yes", true, "", "yes")]
    [TestCase("Ja.", true, "", "yes")]
    [TestCase("yeah", true, "", "yes")]
    [TestCase("Yes please.", true, "", "yes")]
    [TestCase("yeah", false, "yeah", "yes")]
    [TestCase("show me", false, "show me", "show me")]
    [TestCase("ja", false, "ja", "yes")]
    public void AtThePrompt_TheWordOpensThePhoto(string typed, bool hasPhoto, string passed, string asked)
    {
        _answers.HasPhoto = hasPhoto;
        using var lines = Lines(typed);

        Assert.That((lines.ReadLine(), string.Join(",", _answers.Given)), Is.EqualTo((passed, asked)));
    }

    /// <summary>A yes to one of the chat's own questions reaches that question, and opens no photo.</summary>
    [TestCase("yes")]
    [TestCase("Ja.")]
    [TestCase("sure")]
    [TestCase("show me")]
    [TestCase("wys my")]
    public void AtAQuestion_TheWordIsItsAnswer(string typed)
    {
        _answers.HasPhoto = true;
        using var lines = Lines(typed);
        using var turn = UsageScope.Begin(session: "chat", turn: 1);

        Assert.That((lines.ReadLine(), _answers.Given.Count), Is.EqualTo((typed, 0)));
    }

    /// <summary>
    /// Once a line went to the AI its answer stands under any offer, so a yes counts for none any more. One of the
    /// program's own words changes nothing.
    /// </summary>
    [Test]
    public void AfterALineForTheAi_NoYesCountsForAnOffer()
    {
        using var lines = Lines("listen\nis it warm?\nyes");
        lines.ReadLine();
        lines.ReadLine();
        lines.ReadLine();

        Assert.That(_answers.Given, Is.EqualTo((string[])["Listen", "ForgetOffer", "yes"]));
    }

    /// <summary>
    /// There is room for the AI while a line is typed at the prompt, and none once it came or at a question, where the
    /// person answers.
    /// </summary>
    [TestCase(false, true)]
    [TestCase(true, false)]
    public async Task ThereIsRoom_OnlyAtThePrompt(bool atAQuestion, bool hasRoom)
    {
        var pause = new ChatPause();
        var during = false;
        using var lines = new TypedLines(new Asked(() => during = HasRoom(pause)), Eye, () => Task.FromResult(Eye),
            _answers)
        {
            Pause = pause
        };
        using (atAQuestion ? UsageScope.Begin(session: "chat", turn: 1) : null)
            lines.ReadLine();

        Assert.That((during, HasRoom(pause)), Is.EqualTo((hasRoom, false)));
        // Whoever waits hears of the room as soon as there is some.
        var waits = pause.WaitAsync(TimeSpan.FromMinutes(1), TimeProvider.System, CancellationToken.None);
        pause.Begin();
        Assert.That(await waits, Is.True);
    }

    /// <summary>Whether there is room now.</summary>
    private static bool HasRoom(ChatPause pause) =>
        pause.WaitAsync(TimeSpan.Zero, TimeProvider.System, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>These typed lines, before a chat whose Eye was never read.</summary>
    private TypedLines Lines(string typed) => new(new StringReader(typed), Eye, () => Task.FromResult(Eye), _answers);

    /// <summary>Someone who types one line, at which something is looked at.</summary>
    private sealed class Asked(Action whileTyping) : TextReader
    {
        /// <inheritdoc />
        public override string ReadLine()
        {
            whileTyping();
            return "hello";
        }
    }
}
