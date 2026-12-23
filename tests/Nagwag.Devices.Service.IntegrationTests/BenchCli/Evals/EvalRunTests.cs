using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// A whole run of "move 9 degrees left" on the program's own host, with a model the test plays: what it counts, what it
/// keeps, what it says, and when it stops asking.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EvalRunTests
{
    /// <summary>A play that goes right: a picture, and then the one right order.</summary>
    private static readonly EyeCall[] Right = [EyeCall.Picture, EyeCall.Pan(-26)];

    /// <summary>A play that goes wrong: 9 degrees to the other side.</summary>
    private static readonly EyeCall[] Wrong = [EyeCall.Picture, EyeCall.Pan(-8)];

    /// <summary>
    /// How many times the model is asked in a play of either kind: for each call, and for its last words.
    /// </summary>
    private const int RequestsInAPlay = 3;

    /// <summary>The hash a person accepted for the pretend Eye's tools.</summary>
    private string _hash = "";

    /// <summary>Accepts the tools as the pretend Eye words them now, once for all the tests.</summary>
    [OneTimeSetUp]
    public async Task AcceptTheToolsAsync()
    {
        await using var eye = await PretendEye.StartAsync();
        _hash = await PersonsSettings.HashOfAsync(eye);
    }

    /// <summary>
    /// Ten plays that go right pass. The run's file holds them all, with the tokens and the cost, and the person reads
    /// the count of every fact and the cost in rand.
    /// </summary>
    [Test]
    public async Task TenRightPlays_Pass()
    {
        using var settings = Accepted();
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), Tokens(1000, 100));

        var (run, screen) = await RunAsync(model);

        Assert.That(run.Plays, Has.Count.EqualTo(10));
        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(run.Facts.Select(fact => (fact.Met, fact.Of)), Has.Exactly(5).EqualTo((10, 10)));
            Assert.That(screen, Does.Contain("quiet until yes: met 10 of 10"));
            Assert.That(screen, Does.Contain("Passed: every fact was met in all 10 plays."));
            // 30 requests, each 1000 tokens in at $0.10 a million and 100 out at $0.50.
            Assert.That(run.Usage!.Cost, Is.EqualTo(0.0045m));
            Assert.That(screen, Does.Contain("30 requests").And.Contain("R0.09"));
            Assert.That(screen, Does.Not.Contain("at least"), "Every request was answered.");
        });

        var file = settings.FindRecords().Single();
        var kept = JsonNode.Parse(await File.ReadAllTextAsync(file))!;
        Assert.Multiple(() =>
        {
            Assert.That(screen, Does.Contain(file));
            Assert.That(kept["verdict"]!.GetValue<string>(), Is.EqualTo("passed"));
            Assert.That(kept["provider"]?.GetValue<string>(), Is.EqualTo(ScriptedProvider.ProviderName));
            Assert.That(kept["model"]!.GetValue<string>(), Is.EqualTo("claude-haiku-5-5"));
            Assert.That(kept["thinking"]?.GetValue<string>(), Is.EqualTo("medium"));
            Assert.That(kept["promptHash"]?.GetValue<string>(), Has.Length.EqualTo(64));
            Assert.That(kept["startedAt"]!.GetValue<string>(), Does.EndWith("Z"));
            Assert.That(kept["plays"]!.AsArray(), Has.Count.EqualTo(10));
            Assert.That(kept["plays"]![9]!["turns"]![0]!["played"]!["said"]!.AsArray().Last()!.GetValue<string>(),
                Is.EqualTo("Done."));
            Assert.That(kept["usage"]!["cost"]!.GetValue<decimal>(), Is.EqualTo(0.0045m));
            Assert.That(kept["shownIn"]!["code"]!.GetValue<string>(), Is.EqualTo("ZAR"));
        });
    }

    /// <summary>
    /// One wrong play in ten makes the run red, and what that play did is told with the model's words.
    /// </summary>
    [Test]
    public async Task OneWrongPlay_MakesItRed()
    {
        using var settings = Accepted();
        var model = Scripted([Right, Right, Wrong, .. Enumerable.Repeat(Right, 7)], Tokens(1000, 100));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(run.Plays, Has.Count.EqualTo(10), "It goes on after a miss, since the count is what it's for.");
            Assert.That(screen, Does.Contain("Play 3 of 10: missed."));
            Assert.That(screen, Does.Contain("was asked eye_camera_set_pan({\"degrees\":-8})"));
            Assert.That(screen, Does.Contain("To \"move 9 degrees left\" it said: Done."));
            Assert.That(screen, Does.Contain("asked: met 9 of 10"));
            Assert.That(screen, Does.Contain("no error: met 10 of 10"));
            Assert.That(screen, Does.Contain("Not passed: 1 of 10 plays missed a fact."));
            Assert.That(settings.FindRecords(), Has.Length.EqualTo(1));
        });
    }

    /// <summary>
    /// A model that can't be reached any more ends the run. The play it broke is counted nowhere, the plays before it
    /// are kept, and the run is called no pass and no fail.
    /// </summary>
    [Test]
    public async Task AModelOutOfReach_IsNoPassAndNoFail()
    {
        using var settings = Accepted();
        var model = Scripted([Right, Right], Tokens(1000, 100),
            () => new HttpRequestException(HttpRequestError.ConnectionError, "No such host is known."));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Facts.Select(fact => (fact.Met, fact.Of)), Has.Exactly(5).EqualTo((2, 2)));
            Assert.That(screen, Does.Contain("no pass and no fail. Measured: 2 of 10 plays."));
            Assert.That(screen, Does.Contain("The model couldn't be reached (ConnectionError)."));
            Assert.That(screen, Does.Not.Contain("Passed").And.Not.Contain("missed"));
            Assert.That(run.Usage!.Requests, Is.EqualTo(2 * RequestsInAPlay), "What was paid for is kept.");
        });

        var kept = JsonNode.Parse(await File.ReadAllTextAsync(settings.FindRecords().Single()))!;
        Assert.That(kept["verdict"]!.GetValue<string>(), Is.EqualTo("unfinished"));
        Assert.That(kept["stopped"]!.GetValue<string>(), Does.Contain("couldn't be reached"));
    }

    /// <summary>
    /// The framework counts no request that failed, though it may have been paid for. So the cost told is then a least
    /// one, on the screen and in the file, with how many requests it leaves out.
    /// </summary>
    [Test]
    public async Task ARequestThatFails_MakesTheCostALeastOne()
    {
        using var settings = Accepted();
        var model = Scripted([Right], Tokens(1000, 100), () => new IOException("the answer broke off"));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(run.Usage!.Requests, Is.EqualTo(RequestsInAPlay));
            Assert.That(model.Requests.All, Has.Count.EqualTo(RequestsInAPlay + 1));
            Assert.That(screen, Does.Contain("Requests that failed after they were asked: 1."));
            Assert.That(screen, Does.Contain("the run cost at least the amount above"));
        });
        var kept = JsonNode.Parse(await File.ReadAllTextAsync(settings.FindRecords().Single()))!;
        Assert.That(kept["failedRequests"]?.GetValue<int>(), Is.EqualTo(1));
    }

    /// <summary>
    /// A person's stop while the model is being asked ends the run there, though a request that is cut off looks just
    /// like one that ran out of time.
    /// </summary>
    [Test]
    public async Task AStopWhileTheModelIsAsked_EndsTheRun()
    {
        using var settings = Accepted();
        using var stop = new CancellationTokenSource();
        var model = Scripted([Right], Tokens(1000, 100), () =>
        {
            stop.Cancel();
            return new TaskCanceledException();
        });

        var (run, screen) = await RunAsync(model, stopping: stop.Token);

        AssertStoppedByHand(run, screen, model, plays: 1, requests: RequestsInAPlay + 1);
    }

    /// <summary>
    /// A stop at a moment when no request is out is heard as well: between two plays, or once an agent is made and has
    /// yet to be asked. Nothing is asked after it.
    /// </summary>
    [TestCase("Play 1 of 10", 1)]
    [TestCase("About to ask", 0)]
    public async Task AStopBetweenRequests_EndsTheRun(string moment, int plays)
    {
        using var settings = Accepted();
        using var stop = new CancellationTokenSource();
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), Tokens(1000, 100));

        var (run, screen) = await RunAsync(model, new WatchedScreen(moment, stop.Cancel), stop.Token);

        AssertStoppedByHand(run, screen, model, plays, requests: plays * RequestsInAPlay);
    }

    /// <summary>A stop while the Eye starts, before there is any agent to hear it, leaves the model unasked.</summary>
    [Test]
    public async Task AStopWhileTheEyeStarts_EndsTheRun()
    {
        using var settings = Accepted();
        using var stop = new CancellationTokenSource();
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), Tokens(1000, 100));

        var stopped = StopOnceTheEyeListensAsync(stop);
        var (run, screen) = await RunAsync(model, stopping: stop.Token);
        await stopped;

        AssertStoppedByHand(run, screen, model, plays: 0, requests: 0);
    }

    /// <summary>
    /// A save that fails leaves the file as it last was, whole. The run asks nothing more, and still ends with its
    /// counts, its cost and why it stopped.
    /// </summary>
    [Test]
    public async Task ASaveThatFails_LeavesTheLastGoodFile_AndStillSaysWhatItCameTo()
    {
        using var settings = Accepted();
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), Tokens(1000, 100));
        // A folder where the next save is first written, so it fails as it would on a full disk.
        var screen = new WatchedScreen("Play 2 of 10",
            () => Directory.CreateDirectory($"{settings.FindRecords().Single()}.saving"));

        var (run, written) = await RunAsync(model, screen);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(2 * RequestsInAPlay));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(written, Does.Contain("asked: met 2 of 2"));
            Assert.That(written, Does.Contain("The run couldn't be saved"));
            Assert.That(written, Does.Contain("6 requests"));
            Assert.That(written, Does.Not.Contain("The whole run, with the model's own words, is kept in"));
        });
        var kept = JsonNode.Parse(await File.ReadAllTextAsync(settings.FindRecords().Single()))!;
        Assert.That(kept["plays"]!.AsArray(), Has.Count.EqualTo(1));
    }

    /// <summary>
    /// Where nothing can be saved at all, that is found and said before a word is asked, with no stack trace.
    /// </summary>
    [Test]
    public async Task NowhereToSaveIt_AsksNothing()
    {
        // A file is in the way of the folder.
        using var settings = Accepted(("Agent:LogDirectory", typeof(EvalRun).Assembly.Location));
        var model = Scripted([Right], Tokens(1000, 100));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain("The run couldn't be saved"));
        });
    }

    /// <summary>
    /// What it is about to ask, how often and up to what cost is on the screen before the model hears a word.
    /// </summary>
    [Test]
    public async Task ItSaysWhatItWillAsk_BeforeItAsks()
    {
        using var settings = Accepted();
        var screen = new StringWriter();
        var before = "";
        var model = Scripted([], Tokens(1000, 100), () =>
        {
            before = screen.ToString();
            return new HttpRequestException(HttpRequestError.ConnectionError, "No.");
        });

        await new EvalRun(new LiveBench(new ScriptedProvider(model)), screen).RunAsync(MoveNineLeft.Conversation);

        Assert.That(before, Does.Contain("About to ask claude-haiku-5-5 (provider scripted, thinking medium)"));
        Assert.That(before, Does.Contain("\"move 9 degrees left\" 10 times"));
        Assert.That(before, Does.Contain("once it has spent $0.02, about R0.40."));
    }

    /// <summary>
    /// Once the limit is spent nothing more is asked, wherever in a play that is, and a setting that turns the ledger
    /// off can't blind it.
    /// </summary>
    [TestCase("true")]
    [TestCase("false")]
    public async Task ItStops_AtItsSpendingLimit(string ledger)
    {
        using var settings = Accepted(("Agent:UsageLedger", ledger));
        // 60,000 tokens in cost $0.006 a request, so the fourth takes the run past $0.02 in its second play.
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), Tokens(60_000, 0));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(4));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Plays, Has.Count.EqualTo(1));
            Assert.That(run.Usage!.Cost, Is.EqualTo(0.024m));
            Assert.That(screen, Does.Contain("It reached its spending limit, $0.02, about R0.40,"));
        });
    }

    /// <summary>
    /// A cost that can't be known is told as unknown, never as nothing, and a limit that can't count stops the run at
    /// once.
    /// </summary>
    [Test]
    public async Task AnUnknownCost_StopsIt_AndIsCalledUnknown()
    {
        using var settings = Accepted();
        var model = Scripted(Enumerable.Repeat(Right, EvalRun.Plays), null);

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(1));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Usage!.Cost, Is.Null);
            Assert.That(screen, Does.Contain("price unknown"));
            Assert.That(screen, Does.Contain("What a request to claude-haiku-5-5 costs isn't known"));
        });
    }

    /// <summary>
    /// With tools the person never accepted, the program accepts none for them: the model is asked nothing, and the
    /// person reads how to do it.
    /// </summary>
    [Test]
    public async Task ToolsNobodyAccepted_AskNothing()
    {
        using var settings = new PersonsSettings([]);
        var model = Scripted([Right], Tokens(1000, 100));

        var (run, screen) = await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain("The agent can't use the Eye's tools"));
            Assert.That(screen, Does.Contain("Measured: 0 of 10 plays."));
        });
    }

    /// <summary>The person's settings, with the pretend Eye's tools accepted and these over them.</summary>
    private PersonsSettings Accepted(params (string Name, string Value)[] more)
    {
        var settings = new Dictionary<string, string?> { [PersonsSettings.HashSetting] = _hash };
        foreach (var (name, value) in more)
            settings[name] = value;
        return new PersonsSettings(settings);
    }

    /// <summary>
    /// Runs the conversation with this model, on this screen when one is given and until this stop, and gives back the
    /// run and all it wrote.
    /// </summary>
    private static async Task<(EvalRunRecord Run, string Screen)> RunAsync(ScriptedModel model,
        StringWriter? screen = null, CancellationToken stopping = default)
    {
        screen ??= new StringWriter();
        var bench = new LiveBench(new ScriptedProvider(model));

        var run = await new EvalRun(bench, screen).RunAsync(MoveNineLeft.Conversation, stopping);

        return (run, screen.ToString());
    }

    /// <summary>Asks for a stop as soon as something answers on the Eye's port, while the Eye still starts.</summary>
    private static async Task StopOnceTheEyeListensAsync(CancellationTokenSource stop)
    {
        await StopMoment.WaitUntilTheEyeListensAsync();
        await stop.CancelAsync();
    }

    /// <summary>
    /// The run ended because he stopped it, after this many plays and with the model asked this often and no more.
    /// </summary>
    private static void AssertStoppedByHand(EvalRunRecord run, string screen, ScriptedModel model, int plays,
        int requests) => Assert.Multiple(() =>
    {
        Assert.That(model.Requests.All, Has.Count.EqualTo(requests));
        Assert.That(run.Plays, Has.Count.EqualTo(plays));
        Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(screen, Does.Contain("You stopped it."));
    });

    /// <summary>
    /// A model that makes each play's calls and then says it is done, each reply taking these tokens. With its script
    /// used up it says it is done, or fails in this way.
    /// </summary>
    private static ScriptedModel Scripted(IEnumerable<EyeCall[]> plays, UsageDetails? usage,
        Func<Exception>? failure = null)
    {
        var model = new ScriptedModel
        {
            Usage = usage,
            Failure = failure
        };
        foreach (var play in plays)
        {
            foreach (var call in play)
                model.AddReply(call.Written());
            model.AddDone();
        }

        return model;
    }

    /// <summary>What one reply took: this many tokens in and this many out.</summary>
    private static UsageDetails Tokens(long input, long output) => new()
    {
        InputTokenCount = input,
        OutputTokenCount = output
    };
}
