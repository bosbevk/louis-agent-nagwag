using Nagwag.Bench.Cli.Typing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Typing;

/// <summary>
/// What becomes of each line a person types before the chat gets it: a yes for the whole chat is never one, and nothing
/// typed after another Eye took over gets through.
/// </summary>
public sealed class TypedLinesTests
{
    /// <summary>What is said to a yes for the whole chat.</summary>
    private const string NoYesForTheChat =
        """
        This program asks before every act, so there is no yes for the whole chat.
        If it was asking, that counted as a no: order again and answer y.
        """;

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
    /// Both words the framework takes as a yes for the whole chat, in any case, reach it as a blank line, which is a no
    /// at a question, and the person is told.
    /// </summary>
    [TestCase("a")]
    [TestCase(" A ")]
    [TestCase("forthischat")]
    public void AYesForTheChat_IsNoAnswer_AndIsSaid(string typed)
    {
        var notes = new StringWriter();
        using var lines = Lines(typed, Pretend, () => Pretend, notes);

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.Empty);
            Assert.That(notes.ToString().TrimEnd(), Is.EqualTo(NoYesForTheChat));
            Assert.That(lines.HasEnded, Is.False);
        });
    }

    /// <summary>
    /// An Eye that noticed someone, or whose part went wrong, is still the same Eye, for an order and for one of the
    /// chat's own commands.
    /// </summary>
    [TestCase("pan to 20")]
    [TestCase("/tools")]
    public void TheSameEye_InAnotherState_PassesTheLine(string typed)
    {
        var overheated = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated);
        var health = new HealthReply(OperatingState.Detection, Readiness.Lost, [overheated], null, [],
            [DevicePart.Speaker], SwitchState.Off, LastWaking: null);
        using var lines = Lines(typed, Pretend, () => HealthRead.Of(health));

        Assert.Multiple(() =>
        {
            Assert.That(lines.ReadLine(), Is.EqualTo(typed));
            Assert.That(lines.HasEnded, Is.False);
        });
    }

    /// <summary>
    /// One of the chat's own commands ends the input as an order does, since its answer would tell of the Eye that is
    /// gone.
    /// </summary>
    [Test]
    public void ACommand_AtAnotherEye_EndsTheInput()
    {
        using var lines = Lines("/tools", Pretend, () => Real);

        AssertEnds(lines);
    }

    /// <summary>Another list of pretend parts is another Eye, so the line goes nowhere and the input ends.</summary>
    [TestCaseSource(nameof(OtherEyes))]
    public void OtherPretendParts_EndTheInput(HealthRead opening, HealthRead now)
    {
        using var lines = Lines("y", opening, () => now);

        AssertEnds(lines);
    }

    /// <summary>An Eye that could be read as the chat opened and can't be now ends the input too.</summary>
    [Test]
    public void AnEyeNoLongerRead_EndsTheInput()
    {
        using var lines = Lines("y", Pretend, () => Unread);

        AssertEnds(lines);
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
            TextWriter.Null);

        AssertEnds(lines);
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
    private static TypedLines Lines(string typed, HealthRead opening, Func<HealthRead> now, TextWriter? notes = null) =>
        new(new StringReader(typed), opening, () => Task.FromResult(now()), notes ?? TextWriter.Null);

    /// <summary>The health of an Eye in this state with these parts pretend.</summary>
    private static HealthRead Eye(OperatingState state, params DevicePart[] pretend) =>
        HealthRead.Of(new HealthReply(state, Readiness.Ready, [], null, [], pretend, SwitchState.Off,
            LastWaking: null));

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
