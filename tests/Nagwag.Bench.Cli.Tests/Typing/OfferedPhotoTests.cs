using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Tests.Opening;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Typing;

/// <summary>
/// The words that answer an offered photo, which go to the AI like any line unless the Eye is away, what stands before
/// a line that goes there, and when the chat waits for a line, which is the only time the AI is woken.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class OfferedPhotoTests
{
    private static readonly HealthRead Eye = HealthRead.Unread(new TimeoutException());

    /// <summary>An Eye that was read as the chat opened, so one that can't be read later is away.</summary>
    private static readonly HealthRead Watching = HealthRead.Of(new HealthReply(OperatingState.Watching,
        Readiness.Ready, [], null, [], [], SwitchState.Off, NewestEvent: null, PiWarmth.Unread));

    private readonly KeptAnswers _answers = new() { Told = "told: " };

    /// <summary>
    /// Right after an offer a clear yes, or a bare "show me", opens the photo by the program itself. No line reaches
    /// the AI, and the Eye isn't even asked how it is.
    /// </summary>
    [TestCase("yes")]
    [TestCase("Ja.")]
    [TestCase("yeah")]
    [TestCase("yebo")]
    [TestCase("Yes please.")]
    [TestCase("show me")]
    [TestCase(" Show Me. ")]
    [TestCase("Wys my.")]
    public void RightAfterAnOffer_TheProgramOpensThePhoto_AndAsksNoAi(string typed)
    {
        _answers.IsOfferLast = true;
        var reads = 0;
        using var lines = Lines(typed, () =>
        {
            reads++;
            return Watching;
        });

        var passed = lines.ReadLine();

        Assert.That((passed, string.Join(",", _answers.Given), _answers.Sent.Count, reads),
            Is.EqualTo(("", "just offered", 0, 0)));
    }

    /// <summary>
    /// With something else said last, the word goes to the AI with what was told before it, and nothing opens. So does
    /// a line that only holds the word, even right after an offer.
    /// </summary>
    [TestCase("yes", false, "just offered")]
    [TestCase("show me", false, "just offered")]
    [TestCase("who is woman 2? show me", true, "")]
    [TestCase("no", true, "")]
    public void OtherwiseTheWordGoesToTheAi_AfterWhatWasTold(string typed, bool isOfferLast, string asked)
    {
        (_answers.HasPhoto, _answers.IsOfferLast) = (true, isOfferLast);
        using var lines = Lines(typed, () => Watching);

        Assert.That((lines.ReadLine(), string.Join(",", _answers.Given)), Is.EqualTo(($"told: {typed}", asked)));
    }

    /// <summary>
    /// While the Eye is away no line reaches the AI, and a bare "show me" still opens the last photo. A yes opens one
    /// only right after its offer. With nothing to open the person hears that the Eye is away.
    /// </summary>
    [TestCase("show me", true, "just offered,any offered")]
    [TestCase("Wys my.", true, "just offered,any offered")]
    [TestCase("show me", false, "just offered,any offered,SayEyeIsAway")]
    [TestCase("yes", true, "just offered,SayEyeIsAway")]
    [TestCase("who is woman 2? show me", true, "SayEyeIsAway")]
    public void WithTheEyeAway_TheBareWordOpensThePhoto(string typed, bool hasPhoto, string asked)
    {
        _answers.HasPhoto = hasPhoto;
        using var lines = Lines(typed, () => Eye);

        Assert.That((lines.ReadLine(), string.Join(",", _answers.Given), _answers.Sent.Count),
            Is.EqualTo(("", asked, 0)));
    }

    /// <summary>
    /// What was told is put only before a line that goes to the AI, never before a command of the chat's own or one of
    /// the program's words.
    /// </summary>
    [TestCase("/usage")]
    [TestCase("  /tools")]
    [TestCase("exit")]
    [TestCase("quiet")]
    [TestCase("listen")]
    [TestCase("  ")]
    public void NothingIsPutBefore_ALineThatIsNotForTheAi(string typed)
    {
        using var lines = Lines(typed, () => Watching);

        var passed = lines.ReadLine();

        Assert.That((passed is "" || passed == typed, _answers.Sent.Count), Is.EqualTo((true, 0)));
    }

    /// <summary>A yes to one of the chat's own questions reaches that question, and opens no photo.</summary>
    [TestCase("yes")]
    [TestCase("Ja.")]
    [TestCase("yeah")]
    [TestCase("Yes please.")]
    [TestCase("sure")]
    [TestCase("show me")]
    [TestCase("wys my")]
    public void AtAQuestion_TheWordIsItsAnswer(string typed)
    {
        _answers.HasPhoto = true;
        using var lines = Lines(typed, () => Watching);
        using var turn = UsageScope.Begin(session: "chat", turn: 1);

        Assert.That((lines.ReadLine(), _answers.Given.Count, _answers.Sent.Count), Is.EqualTo((typed, 0, 0)));
    }

    /// <summary>
    /// Once a line went to the AI its answer stands under any offer, so a yes counts for none any more. One of the
    /// program's own words changes nothing.
    /// </summary>
    [Test]
    public void AfterALineForTheAi_NoYesCountsForAnOffer()
    {
        var reads = new Queue<HealthRead>([Watching, Eye]);
        using var lines = Lines("listen\nis it warm?\nyes", reads.Dequeue);
        lines.ReadLine();
        lines.ReadLine();
        lines.ReadLine();

        Assert.That(_answers.Given,
            Is.EqualTo((string[])["Listen", "ForgetOffer", "just offered", "SayEyeIsAway"]));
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

    /// <summary>These typed lines, before a chat whose Eye was read as it opened and reads like this now.</summary>
    private TypedLines Lines(string typed, Func<HealthRead> now) =>
        new(new StringReader(typed), Watching, () => Task.FromResult(now()), _answers);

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
