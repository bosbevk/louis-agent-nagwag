using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets.ScriptedBench;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

/// <summary>
/// A run of several conversations, with a model the test plays: they share one record, one spending limit and one
/// verdict, and a conversation that was never reached is never taken for one that went right.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EvalSetTests
{
    /// <summary>A play of <see cref="ToTheRight"/> that goes right.</summary>
    private static readonly EyeCall[] RightToo = [EyeCall.Picture, EyeCall.Pan(-3)];

    /// <summary>The hash a person accepted for the pretend Eye's tools.</summary>
    private string _hash = "";

    /// <summary>The first two conversations of the file, each played twice.</summary>
    private static EvalConversation[] Two =>
        [MoveNineLeft with { Repeats = 2 }, ToTheRight with { Repeats = 2 }];

    /// <summary>The second conversation of the file, "move 14 degrees to the right".</summary>
    private static EvalConversation ToTheRight => Find("move-14-degrees-right");

    /// <summary>Accepts the tools as the pretend Eye words them now, once for all the tests.</summary>
    [OneTimeSetUp]
    public async Task AcceptTheToolsAsync()
    {
        await using var eye = await PretendEye.StartAsync();
        _hash = await PersonsSettings.HashOfAsync(eye);
    }

    /// <summary>
    /// When every play of every conversation goes right the set passes, and one file holds them all.
    /// </summary>
    [Test]
    public async Task EveryConversationRight_PassesTheSet()
    {
        using var settings = Accepted(_hash);
        var model = Scripted([Right, Right, RightToo, RightToo], Tokens(1000, 100));

        var (run, screen) = await RunAsync(model, Two);

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(screen, Does.Contain("Conversations: 2. Plays: 4."));
            Assert.That(screen, Does.Contain("once it has spent $0.20, about R4.00."));
            Assert.That(screen, Does.Contain("move-14-degrees-right, 2 times:"));
            Assert.That(screen, Does.Contain("move-14-degrees-right: 2 right, of 2 measured and 2 planned"));
            Assert.That(screen, Does.Contain("Passed: every fact was met in all 4 plays."));
        });
        var file = Directory.GetFiles(settings.Logs, "*-all.json", SearchOption.AllDirectories).Single();
        var kept = JsonNode.Parse(await File.ReadAllTextAsync(file))!;
        Assert.Multiple(() =>
        {
            Assert.That(kept["verdict"]!.GetValue<string>(), Is.EqualTo("passed"));
            Assert.That(kept["conversations"]!.AsArray().Select(told => told!["id"]!.GetValue<string>()),
                Is.EqualTo(new[] { "move-9-degrees-left", "move-14-degrees-right" }));
            Assert.That(kept["conversations"]![1]!["plays"]!.AsArray(), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// A miss in the first conversation doesn't end the set, since the count is what it is for. The set isn't passed,
    /// and the person reads whose miss it was, whichever of the two it was.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AMiss_DoesntEndTheSet_AndMakesItRed(bool first)
    {
        using var settings = Accepted(_hash);
        EyeCall[][] plays = first ? [Wrong, Right, RightToo, RightToo] : [Right, Right, Wrong, RightToo];

        var (run, screen) = await RunAsync(Scripted(plays, Tokens(1000, 100)), Two);

        var missed = first ? "move-9-degrees-left" : "move-14-degrees-right";
        Assert.Multiple(() =>
        {
            Assert.That(run.Measured, Is.EqualTo(4));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(screen, Does.Contain($"{missed}: 1 right, of 2 measured and 2 planned"));
            Assert.That(screen, Does.Contain("Not passed: 1 of 4 plays missed a fact."));
            Assert.That(screen, Does.Contain($"They were of: {missed}{Environment.NewLine}"));
        });
    }

    /// <summary>
    /// Each conversation gets an Eye in its own scene: asked the same, one agent reads that someone is there and the
    /// next that nobody is.
    /// </summary>
    [Test]
    public async Task EachConversation_GetsAnEyeInItsOwnScene()
    {
        using var settings = Accepted(_hash);
        var model = Scripted([[EyeCall.Presence], [EyeCall.Presence]], Tokens(1000, 100));
        EvalConversation[] both =
        [
            Find("is-someone-there") with { Repeats = 1 }, Find("so-nobody-outside") with { Repeats = 1 }
        ];

        var (run, screen) = await RunAsync(model, both);

        Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
        // The newest message of each request, with the quotes of the answer in it as the Eye wrote them.
        var read = model.Requests.All.Select(asked => asked.Parts.Values.Last().Replace("\\\"", "\"")).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(read[1], Does.Contain("\"radar\":{\"detected\":true"));
            Assert.That(read[3], Does.Contain("\"radar\":{\"detected\":false"));
        });
    }

    /// <summary>
    /// One limit counts over the whole set. Neither conversation spends it alone; together they do, in the second,
    /// and then the third isn't begun and shows as not measured.
    /// </summary>
    [Test]
    public async Task TheLimit_CountsAcrossConversations()
    {
        using var settings = Accepted(_hash);
        // 60,000 tokens in and 12,000 out cost $0.012 a request, so four plays of three requests cost $0.144.
        var model = Scripted([.. Enumerable.Repeat(Right, 4), .. Enumerable.Repeat(RightToo, 4)],
            Tokens(60_000, 12_000));
        EvalConversation[] three =
        [
            MoveNineLeft with { Repeats = 4 }, ToTheRight with { Repeats = 4 }, Find("tilt-down-8")
        ];

        var (run, screen) = await RunAsync(model, three);

        Assert.Multiple(() =>
        {
            // The seventeenth takes it to $0.204, in the second play of the second conversation.
            Assert.That(model.Requests.All, Has.Count.EqualTo(17));
            Assert.That(run.Usage!.Cost, Is.EqualTo(0.204m));
            Assert.That(run.Conversations.Select(told => told.Plays.Count), Is.EqualTo(new[] { 4, 1, 0 }));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain("It reached its spending limit, $0.20, about R4.00,"));
            Assert.That(screen, Does.Contain("move-14-degrees-right: 1 right, of 1 measured and 4 planned"));
            Assert.That(screen, Does.Contain("tilt-down-8: not measured"));
            Assert.That(screen, Does.Contain("no pass and no fail. Measured: 5 of 18 plays."));
        });
    }

    /// <summary>
    /// A model that is gone after the first conversation ends the set. What was measured is kept, the rest is in the
    /// file as never measured, and the set is no pass though everything measured was right.
    /// </summary>
    [Test]
    public async Task AStop_LeavesTheRestNotMeasured()
    {
        using var settings = Accepted(_hash);
        var model = Scripted([Right, Right], Tokens(1000, 100),
            () => new HttpRequestException(HttpRequestError.ConnectionError, "No such host is known."));

        var (run, screen) = await RunAsync(model, Two);

        Assert.Multiple(() =>
        {
            Assert.That(run.Conversations.Select(told => told.Verdict),
                Is.EqualTo(new[] { EvalVerdict.Passed, EvalVerdict.Unfinished }));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Stopped, Does.Contain("couldn't be reached"));
            Assert.That(model.Requests.All, Has.Count.EqualTo(2 * RequestsInAPlay + 1));
            Assert.That(screen, Does.Contain("move-14-degrees-right: not measured"));
        });
    }

    /// <summary>
    /// A set passes only when it was played to its end and all of it went right, whatever order the rest came in.
    /// </summary>
    [Test]
    public void TheVerdict_IsAPassOnlyWhenAllPassed()
    {
        var passed = new ConversationRecord("a", 1) { Plays = [Play(met: true)] };
        var missed = new ConversationRecord("b", 1) { Plays = [Play(met: false)] };
        var never = new ConversationRecord("c", 1);

        Assert.Multiple(() =>
        {
            Assert.That(VerdictOf(passed, passed), Is.EqualTo(EvalVerdict.Passed));
            Assert.That(VerdictOf(passed, missed), Is.EqualTo(EvalVerdict.Missed));
            Assert.That(VerdictOf(missed, passed), Is.EqualTo(EvalVerdict.Missed));
            Assert.That(VerdictOf(passed, never), Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(VerdictOf(missed, never), Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(VerdictOf(), Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That((int)EvalVerdict.Passed, Is.Zero, "The exit code of a pass, and of nothing else.");
        });
    }

    /// <summary>A play of one turn, with the one fact marked of it met or not.</summary>
    private static EvalPlay Play(bool met)
    {
        var played = new PlayedTurn([], [], 0, 0, [], [], ["Hello."], null);
        return new EvalPlay([new MarkedTurn("hello", played, [new FactMark("head", met, "")])]);
    }

    /// <summary>What a run of these came to.</summary>
    private static EvalVerdict VerdictOf(params ConversationRecord[] conversations) =>
        new EvalRunRecord(EvalFile.All, conversations, DateTimeOffset.UnixEpoch).Verdict;
}
