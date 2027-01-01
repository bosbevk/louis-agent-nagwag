using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Tests.Opening;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Bench.Cli.Typing.Answering;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Typing;

/// <summary>
/// What becomes of each line a person types before the chat gets it: it passes as it was typed, and nothing typed after
/// another Eye took over gets through.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class TypedLinesTests
{
    /// <summary>What the program answered by itself.</summary>
    private readonly KeptAnswers _answers = new();

    /// <summary>A pretend Eye that watches.</summary>
    private static readonly HealthRead Pretend = Eye(OperatingState.Watching, DevicePart.Speaker);

    /// <summary>An Eye with nothing pretend that watches.</summary>
    private static readonly HealthRead Real = Eye(OperatingState.Watching);

    /// <summary>A read that failed.</summary>
    private static readonly HealthRead Unread = HealthRead.Unread(new HttpRequestException());

    /// <summary>Two Eyes that name other parts as pretend, each way round.</summary>
    private static readonly TestCaseData[] OtherEyes =
    [
        new TestCaseData(Pretend, Real).SetName("OtherPretendParts_EndTheInput(pretend, then real)"),
        new TestCaseData(Real, Pretend).SetName("OtherPretendParts_EndTheInput(real, then pretend)")
    ];

    /// <summary>
    /// An Eye that noticed someone, or whose part went wrong, is still the same Eye, for an order, for one of the
    /// chat's own commands and for a letter alone.
    /// </summary>
    [TestCase("pan to 20")]
    [TestCase("/tools")]
    [TestCase("a")]
    public void TheSameEye_InAnotherState_PassesTheLine(string typed)
    {
        var overheated = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated);
        var health = new HealthReply(OperatingState.Detection, Readiness.Lost, [overheated], null, [],
            [DevicePart.Speaker], SwitchState.Off, NewestEvent: null, PiWarmth.Unread);
        using var lines = Lines(typed, Pretend, () => HealthRead.Of(health));

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.EqualTo(typed));
            Assert.That(lines.HasEnded, Is.False);
        });
    }

    /// <summary>
    /// The number moves with each read, and may go missing for a while. It says nothing of which Eye this is, so every
    /// line goes on to the chat.
    /// </summary>
    [Test]
    public void TheSameEye_WarmerOrWithNoNumber_PassesEveryLine()
    {
        var opening = PretendAt(PiWarmth.Reading(52));
        var answers = new Queue<HealthRead>([PretendAt(PiWarmth.Reading(60)), PretendAt(PiWarmth.Unread)]);
        using var lines = Lines("pan to 20\ny", opening, answers.Dequeue);

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.EqualTo("pan to 20"));
            Assert.That(lines.ReadLine(), Is.EqualTo("y"));
            Assert.That(lines.HasEnded, Is.False);
            Assert.That(answers, Is.Empty);
        });
    }

    /// <summary>
    /// One of the chat's own commands ends the input as an order does, since its answer would tell of the Eye that is
    /// gone. A letter alone, which may be typed at a question, ends it too.
    /// </summary>
    [TestCase("/tools")]
    [TestCase("a")]
    public void ACommandOrALetter_AtAnotherEye_EndsTheInput(string typed)
    {
        using var lines = Lines(typed, Pretend, () => Real);

        AssertEnds(lines);
    }

    /// <summary>Another list of pretend parts is another Eye, so the line goes nowhere and the input ends.</summary>
    [TestCaseSource(nameof(OtherEyes))]
    public void OtherPretendParts_EndTheInput(HealthRead opening, HealthRead now)
    {
        using var lines = Lines("y", opening, () => now);

        AssertEnds(lines);
    }

    /// <summary>
    /// An Eye that could be read as the chat opened and can't be now is only away. Its line comes to nothing, which at
    /// a question is a no, the person is told, and once the Eye is back the next line goes on.
    /// </summary>
    [Test]
    public void AnEyeNoLongerRead_RunsNothing_AndTheChatStays()
    {
        var health = new Queue<HealthRead>([Unread, Pretend]);
        using var lines = Lines("y\nagain", Pretend, health.Dequeue);

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.Empty);
            Assert.That(_answers.Given, Is.EqualTo((string[])["SayEyeIsAway"]));
            Assert.That(lines.HasEnded, Is.False);
            Assert.That(lines.ReadLine(), Is.EqualTo("again"));
            Assert.That(_answers.Given, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// With the Eye away a question about what is kept on this computer goes on, held to the kept events. Anything else
    /// does not, and neither does such a question where nobody holds the tools.
    /// </summary>
    [TestCase("what happened yesterday", true, true)]
    [TestCase("show me all photos with a car", true, true)]
    [TestCase("what was the man in the blue shirt holding yesterday?", true, true)]
    [TestCase("show me all photos", true, true)]
    [TestCase("what happened yesterday", false, false)]
    [TestCase("anybody there now?", true, false)]
    [TestCase("look closer at their hands", true, false)]
    [TestCase("take a photo like the one of yesterday", true, false)]
    [TestCase("turn left as you did earlier", true, false)]
    [TestCase("is the camera hotter than yesterday?", true, false)]
    [TestCase("did anybody touch the camera yesterday?", true, true)]
    [TestCase("could you turn to where he was earlier", true, false)]
    [TestCase("show me the gate", true, false)]
    [TestCase("/usage today", true, false)]
    public void WithTheEyeAway_OnlyAQuestionOfWhatIsKept_GoesOn(string typed, bool holds, bool goesOn)
    {
        var answers = new KeptAnswers { HoldsTheTools = holds };
        using var lines = new TypedLines(new StringReader(typed), Pretend, () => Task.FromResult(Unread), answers);

        Assert.That(lines.ReadLine(), Is.EqualTo(goesOn ? typed : ""));
        Assert.That(answers.IsOfKeptAlone ?? false, Is.EqualTo(goesOn));
        Assert.That(answers.Given, Is.EqualTo(goesOn ? [] : (string[])["SayEyeIsAway"]));
    }

    /// <summary>A yes at a question is never such a question, and the Eye's return gives every tool back.</summary>
    [Test]
    public void OnceTheEyeIsBack_EveryToolIsToo()
    {
        var health = new Queue<HealthRead>([Unread, Unread, Pretend]);
        using var lines = Lines(string.Join('\n', Enumerable.Repeat("what happened today", 3)), Pretend,
            health.Dequeue);

        lines.ReadLine();
        Assert.That(_answers.IsOfKeptAlone, Is.True);
        using (UsageScope.Begin(session: "chat", turn: 1)) Assert.That(lines.ReadLine(), Is.Empty);

        lines.ReadLine();
        Assert.That(_answers.IsOfKeptAlone, Is.False);
    }

    /// <summary>The words work with the Eye away too, as nobody looks at it for them. None reaches the AI.</summary>
    [TestCase("quiet", "Quiet")]
    [TestCase(" Quiet ", "Quiet")]
    [TestCase("QUIET", "Quiet")]
    [TestCase("listen", "Listen")]
    public void AWordAlone_IsTheProgramsOwn(string typed, string answer)
    {
        using var lines = Lines(typed, Pretend, () => throw new AssertionException("The Eye was asked."));

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.Empty);
            Assert.That(_answers.Given, Is.EqualTo((string[])[answer]));
            Assert.That(lines.HasEnded, Is.False);
        });
    }

    /// <summary>A word with anything beside it is a question like any other.</summary>
    [TestCase("please be quiet")]
    [TestCase("quiet please")]
    [TestCase("listen!")]
    [TestCase("1")]
    public void AWordInASentence_GoesToTheAi(string typed)
    {
        using var lines = Lines(typed, Pretend, () => Pretend);

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.EqualTo(typed));
            Assert.That(_answers.Given, Is.Empty);
        });
    }

    /// <summary>Leaving needs no Eye, so one that hangs never keeps a person in the chat.</summary>
    [TestCase("exit")]
    [TestCase(" EXIT ")]
    public void Exit_PassesUnasked(string typed)
    {
        using var lines = Lines(typed, Pretend, () => throw new AssertionException("The Eye was asked."));

        Assert.That(lines.ReadLine(), Is.EqualTo(typed));
    }

    /// <summary>Another Eye is said once, by the line that found it, and only where the first Eye was known.</summary>
    [Test]
    public void AnotherEye_IsSaid_WhereTheFirstWasKnown()
    {
        using var known = Lines("y\ny", Pretend, () => Real);
        AssertEnds(known);
        AssertEnds(known);
        Assert.That(_answers.Given, Is.EqualTo((string[])["SayAnotherEye"]));

        using var neverRead = Lines("y", Unread, () => Real);
        AssertEnds(neverRead);
        Assert.That(_answers.Given, Has.Count.EqualTo(1), "Its opening warned of it, and the program's last words do.");
    }

    /// <summary>An Eye nobody could read as the chat opened, and that answers now, may be any Eye.</summary>
    [Test]
    public void AnEyeReadOnlyNow_EndsTheInput()
    {
        using var lines = Lines("y", Unread, () => Pretend);

        AssertEnds(lines);
    }

    /// <summary>
    /// An Eye that couldn't be read at the start and still can't, for whichever reason, tells nothing new, and the
    /// opening already warned of it.
    /// </summary>
    [Test]
    public void AnEyeNeverRead_PassesTheLine()
    {
        using var lines = Lines("y", Unread, () => HealthRead.Unread(new TimeoutException()));

        Assert.That(lines.ReadLine(), Is.EqualTo("y"));
    }

    /// <summary>Once the input ended it stays ended, even with the first Eye back, and nobody asks it again.</summary>
    [Test]
    public void OnceEnded_ItStaysEnded()
    {
        var answers = new Queue<HealthRead>([Real, Pretend]);
        using var lines = Lines("y\ny", Pretend, answers.Dequeue);

        AssertEnds(lines);

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.Null);
            Assert.That(answers, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// The Eye is asked only once a line has been typed, so an Eye swapped while the program waited for it is seen.
    /// </summary>
    [Test]
    public void TheHealthIsRead_AfterTheLineIsTyped()
    {
        var now = Pretend;
        using var lines = new TypedLines(new SlowTypist(() => now = Real), Pretend, () => Task.FromResult(now),
            _answers);

        AssertEnds(lines);
    }

    /// <summary>
    /// The place of the AI's answers hears of a line before the Eye is asked, and again if the line goes no further. A
    /// command of the chat's own is nothing to it, and what is typed at a question only ends that question.
    /// </summary>
    [TestCase("who?", false, false, "Begin, health")]
    [TestCase("who?", true, false, "Begin, health, Leave")]
    [TestCase("/usage", false, false, "health")]
    [TestCase("y", false, true, "EndQuestion, health")]
    public void TheAnswersPlace_HearsOfALine(string typed, bool isAway, bool isAtAQuestion, string expected)
    {
        var place = new KeptPlace();
        using var lines = new TypedLines(new StringReader(typed), Pretend, () =>
        {
            place.Heard.Add("health");
            return Task.FromResult(isAway ? Unread : Pretend);
        }, _answers)
        {
            Answers = place
        };

        using (isAtAQuestion ? UsageScope.Begin(session: "chat", turn: 1) : null) lines.ReadLine();

        Assert.That(string.Join(", ", place.Heard), Is.EqualTo(expected));
    }

    /// <summary>What waits for the chat to open happens once, before the first line is typed.</summary>
    [Test]
    public void WhatWaitsForTheChat_HappensOnce_BeforeTheFirstLine()
    {
        var happened = new List<string>();
        using var lines = new TypedLines(new SlowTypist(() => happened.Add("typed")), Pretend,
            () => Task.FromResult(Pretend), _answers)
        {
            WhenFirstAsked = () => happened.Add("opened")
        };
        Assert.That(happened, Is.Empty);

        lines.ReadLine();
        lines.ReadLine();

        Assert.That(happened, Is.EqualTo(new[] { "opened", "typed", "typed" }));
    }

    /// <summary>A blank line and the end of the input pass as they are, and the Eye isn't asked for either.</summary>
    [Test]
    public void ABlankLine_AndTheEnd_PassUnasked()
    {
        using var lines = Lines("  \n", Pretend, () => throw new AssertionException("The Eye was asked."));

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.EqualTo("  "));
            Assert.That(lines.ReadLine(), Is.Null);
            Assert.That(lines.HasEnded, Is.False);
        });
    }

    /// <summary>Holds that the next line never reaches the chat, and that the lines say they ended.</summary>
    private static void AssertEnds(TypedLines lines) =>
        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.Null);
            Assert.That(lines.HasEnded, Is.True);
        });

    /// <summary>These typed lines, before a chat that opened with this Eye, where this one answers now.</summary>
    private TypedLines Lines(string typed, HealthRead opening, Func<HealthRead> now) =>
        new(new StringReader(typed), opening, () => Task.FromResult(now()), _answers);

    /// <summary>A place for answers that keeps what it hears.</summary>
    private sealed class KeptPlace : IAnswerPlace
    {
        public List<string> Heard { get; } = [];
        public void BeginAnswer() => Heard.Add("Begin");
        public void LeaveAnswer() => Heard.Add("Leave");
        public void EndQuestion() => Heard.Add("EndQuestion");
    }

    /// <summary>The health of an Eye in this state with these parts pretend.</summary>
    private static HealthRead Eye(OperatingState state, params DevicePart[] pretend) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, [], null, [], pretend, SwitchState.Off,
            NewestEvent: null, PiWarmth.Unread));

    /// <summary>The pretend Eye that watches, this warm.</summary>
    private static HealthRead PretendAt(WarmthReply warmth) => HealthRead.Of(Pretend.Health! with { Warmth = warmth });

    /// <summary>Someone whose Eye is swapped while they type.</summary>
    private sealed class SlowTypist(Action whileTyping) : TextReader
    {
        /// <summary>The line, once what happened meanwhile has happened.</summary>
        public override string ReadLine()
        {
            whileTyping();
            return "y";
        }
    }
}
