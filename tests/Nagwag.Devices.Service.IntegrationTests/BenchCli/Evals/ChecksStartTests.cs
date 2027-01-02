using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// The checks' program as a real process, started from a folder that has nothing to do with it. Whatever is missing, it
/// ends by itself with the exit code of a run that proved nothing and says why in plain words. No model is asked and no
/// key of anyone's is used.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ChecksStartTests
{
    /// <summary>What a person adds to have one conversation played.</summary>
    private const string Evals = "evals move-9-degrees-left";

    /// <summary>What a person adds to have them all played.</summary>
    private const string AllEvals = "evals all";

    /// <summary>What a person adds to have the lines typed into the real command line.</summary>
    private const string Typed = "typed";

    /// <summary>What a person adds to have the judge tried on answers whose right marks are known.</summary>
    private const string JudgeTrial = "judge trial";

    /// <summary>The exit code of a run that is no pass and no fail.</summary>
    private const int Unfinished = 2;

    /// <summary>How long the program may take to start an Eye, find the model gone and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);

    /// <summary>
    /// Started with nothing after its name, without saying which conversation, or with words it doesn't know, it asks
    /// no model: it says what to type, what each may cost, and which conversations there are.
    /// </summary>
    [TestCase("")]
    [TestCase("evals")]
    [TestCase("judge")]
    [TestCase("replay")]
    [TestCase("typed twice")]
    [TestCase("scenes now")]
    [TestCase("scenes ask qwen")]
    [TestCase("scenes ask json low")]
    [TestCase("play move-9-degrees-left")]
    public async Task WithoutAWholeCommand_ItSaysHowToRunIt(string asked)
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));

        var written = await RunToItsEndAsync(settings, asked);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- evals all"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- typed"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- judge trial\n"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- judge trial <id>"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- judge <id>"));
            Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- replay <id>"));
            Assert.That(written, Does.Contain("-- scenes\n").And.Contain("-- scenes ask\n").And.Contain("spent $1\n")
                .And.Contain("-- scenes ask gemma\n").And.Contain("-- scenes count,")
                .And.Contain("-- scenes ask json+svg,").And.Contain("-- scenes ask json off\n"));
            Assert.That(written, Does.Contain("spent $0.04").And.Contain("spent $0.20"));
            Assert.That(written, Does.Contain("spent $0.15").And.Contain("spent $0.03").And.Contain("spent $0.05"));
            Assert.That(written, Does.Contain("costs a little"));
            Assert.That(written, Does.Contain("  move-9-degrees-left").And.Contain("  notice-with-the-radar-down"));
            Assert.That(written, Does.Not.Contain("About to"));
        });
    }

    /// <summary>An id that isn't in the file plays nothing, and the person reads the ones that are.</summary>
    [Test]
    public async Task WithAnUnknownConversation_ItNamesTheOnesThereAre()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));

        var written = await RunToItsEndAsync(settings, "evals move-9-degrees-right");

        Assert.That(written, Does.Contain("There is no conversation \"move-9-degrees-right\"."));
        Assert.That(written, Does.Contain("  move-9-degrees-left").And.Not.Contain("About to"));
    }

    /// <summary>
    /// A conversation the judge is asked nothing about has no trial, and the person reads which ones have.
    /// </summary>
    [Test]
    public async Task WithNothingToTryTheJudgeOn_ItNamesWhatThereIs()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));

        var written = await RunToItsEndAsync(settings, $"{JudgeTrial} move-9-degrees-left");

        Assert.That(written, Does.Contain("The trial has nothing for \"move-9-degrees-left\"."));
        Assert.That(written, Does.Contain("  move-too-far-left").And.Not.Contain("About to"));
    }

    /// <summary>
    /// The judge isn't asked about every conversation at once, though a run of them all is kept: that waits for a yes
    /// of its own, and the person reads so.
    /// </summary>
    [Test]
    public async Task WithAllToJudge_ItSaysThatThatWaits()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));
        PlayedRuns.Keep("all", PlayedRuns.Three);

        var written = await RunToItsEndAsync(settings, "judge all");

        Assert.That(written, Does.Contain("The judge can't mark every conversation at once yet."));
        Assert.That(written, Does.Not.Contain("About to"));
    }

    /// <summary>With no key it names the setting that should hold one, and starts no Eye.</summary>
    [TestCase(Evals)]
    [TestCase(AllEvals)]
    [TestCase(Typed)]
    [TestCase(JudgeTrial)]
    public async Task WithNoKey_ItNamesTheSetting(string asked)
    {
        using var settings = Kept((PersonsSettings.KeySetting, " "));

        var written = await RunToItsEndAsync(settings, asked);

        Assert.That(written, Does.Contain($"the setting {PersonsSettings.KeySetting} is missing or blank."));
        Assert.That(written, Does.Not.Contain("About to"));
    }

    /// <summary>
    /// A replay asks no model, so it needs no key. This run has no recording, which ends it, and the model that is
    /// there to be asked hears nothing.
    /// </summary>
    [Test]
    public async Task AReplay_NeedsNoKey_AndAsksNoModel()
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(StatusCodes.Status401Unauthorized, keys);
        using var settings = Kept((PersonsSettings.KeySetting, " "),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));
        var played = PlayedRuns.Keep("all", PlayedRuns.Three);

        var written = await RunToItsEndAsync(settings, $"replay {PlayedRuns.NobodyOutside}");

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain($"About to play back {PlayedRuns.NobodyOutside}, 3 times"));
            Assert.That(written, Does.Contain(played));
            Assert.That(written, Does.Contain("The recording doesn't fit the agent any more."));
            Assert.That(written, Does.Contain("Measured: 0 of 3 plays."));
            Assert.That(keys, Is.Empty);
        });
    }

    /// <summary>
    /// When something else has the Eye's port, such as a tunnel to the bench, it says so, and never says a word to
    /// whatever is there.
    /// </summary>
    [TestCase(Evals)]
    [TestCase(Typed)]
    public async Task WithThePortTaken_ItStops_AndOrdersNothing(string asked)
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));
        using var taken = new TcpListener(IPAddress.Loopback, 5100);
        taken.Start();

        var written = await RunToItsEndAsync(settings, asked);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Port 5100 is taken: close your service or tunnel."));
            Assert.That(written, Does.Contain("no pass and no fail"));
            Assert.That(taken.Pending(), Is.False, "Something was sent to what has the port.");
        });
    }

    /// <summary>
    /// With the real provider and nothing at the model's address it says the model couldn't be reached. The key it had
    /// is on no line of it, and in none of its files.
    /// </summary>
    [Test]
    public async Task WithNoModelToReach_ItSaysSo_AndNeverShowsTheKey()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()));

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("About to ask claude-haiku-5-5"));
            Assert.That(written, Does.Contain("The model couldn't be reached"));
            Assert.That(written, Does.Contain("Measured: 0 of 10 plays."));
            Assert.That(settings.FindRecords(), Has.Length.EqualTo(1));
        });
        await AssertTheKeyIsNowhereAsync(settings, written);
    }

    /// <summary>
    /// Asked for all of them with no model there, it stops at the first, and says of every other that it was not
    /// measured, so none can be taken for one that went right.
    /// </summary>
    [Test]
    public async Task WithNoModelToReach_NoneOfTheSetIsMeasured()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()));

        var written = await RunToItsEndAsync(settings, AllEvals);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Conversations: 29. Plays: 310."));
            Assert.That(written, Does.Contain("once it has spent $0.20, about R4.00."));
            Assert.That(written, Does.Contain("move-9-degrees-left: not measured"));
            Assert.That(written, Does.Contain("take-a-picture-while-watching: not measured"));
            Assert.That(written, Does.Contain("Measured: 0 of 310 plays."));
        });
        await AssertTheKeyIsNowhereAsync(settings, written);
    }

    /// <summary>
    /// A model that answers but refuses was reached, so the person is told to look at the key. The key it was sent is
    /// the one in the command line's user secrets, and though its answer repeats that key, as a gateway in between may
    /// do, it is on no line and in no file, the log's included.
    /// </summary>
    [TestCase(StatusCodes.Status401Unauthorized, 1)]
    [TestCase(StatusCodes.Status500InternalServerError, 3)]
    public async Task WithAModelThatRefuses_ItSaysToCheckTheKey_AndNeverShowsIt(int status, int asked)
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(status, keys);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.EqualTo(Enumerable.Repeat(PersonsSettings.StandInKey, asked)));
            Assert.That(written, Does.Contain("It broke off before everything was measured"));
            Assert.That(written, Does.Contain($"HTTP status {status}"));
            Assert.That(written, Does.Contain("If the model refused, check the key and the account."));
            Assert.That(written, Does.Contain("Measured: 0 of 10 plays."));
            Assert.That(written, Does.Not.Contain("couldn't be reached"));
            Assert.That(settings.FindRecords(), Has.Length.EqualTo(1));
        });
        await AssertTheKeyIsNowhereAsync(settings, written);
    }

    /// <summary>
    /// The real command line writes a refusal's own words to its screen, the key it repeats among them. The person who
    /// has the lines typed is told that the chat broke off and what to check, and the key is on no line and in no file.
    /// </summary>
    [TestCase(StatusCodes.Status401Unauthorized)]
    [TestCase(StatusCodes.Status500InternalServerError)]
    public async Task WithAModelThatRefusesATypedLine_ItSaysToCheckTheKey_AndNeverShowsIt(int status)
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(status, keys);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));

        var written = await RunToItsEndAsync(settings, Typed);

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.Not.Empty.And.All.EqualTo(PersonsSettings.StandInKey));
            Assert.That(written, Does.Contain("The chat broke off with an error."));
            Assert.That(written, Does.Contain("then the key and the account."));
            Assert.That(written, Does.Contain("Lines typed and judged: 0."));
        });
        await AssertTheKeyIsNowhereAsync(settings, written);
    }

    /// <summary>
    /// The judge is asked with the same key. When its model refuses and repeats that key, the trial ends with no mark,
    /// the person is told to look at the key, and the key itself is on no line and in no file.
    /// </summary>
    [TestCase(StatusCodes.Status401Unauthorized, 1)]
    [TestCase(StatusCodes.Status500InternalServerError, 3)]
    public async Task WithAJudgeThatRefuses_ItSaysToCheckTheKey_AndNeverShowsIt(int status, int asked)
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(status, keys);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));

        var written = await RunToItsEndAsync(settings, JudgeTrial);

        var answers = TrialFileReader.ReadBench(EvalFileReader.ReadBench()).Examples.Count;
        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.EqualTo(Enumerable.Repeat(PersonsSettings.StandInKey, asked)));
            Assert.That(written,
                Does.Contain($"About to ask claude-sonnet-5-6 (thinking high) to mark {answers} answers"));
            Assert.That(written, Does.Contain($"HTTP status {status}"));
            Assert.That(written, Does.Contain("If the model refused, check the key and the account."));
            Assert.That(written, Does.Contain($"Marked: 0 of {answers} answers."));
        });
        // No agent runs here, so there is no log. What is left is the run's own file.
        await AssertTheKeyIsNowhereAsync(settings, written, "-trial.json");
    }

    /// <summary>
    /// So it is when the judge is to mark a kept run: the program finds that run, asks with the same key, and when the
    /// model refuses it ends with no mark and the key nowhere.
    /// </summary>
    [Test]
    public async Task WithAJudgeThatRefusesAKeptRun_ItSaysToCheckTheKey_AndNeverShowsIt()
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(StatusCodes.Status401Unauthorized, keys);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));
        var played = PlayedRuns.Keep("all", PlayedRuns.Three);

        var written = await RunToItsEndAsync(settings, $"judge {PlayedRuns.NobodyOutside}");

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.EqualTo(new[] { PersonsSettings.StandInKey }));
            Assert.That(written, Does.Contain("About to ask claude-sonnet-5-6 (thinking high) to mark the first 3"));
            Assert.That(written, Does.Contain(played));
            Assert.That(written, Does.Contain("HTTP status 401").And.Contain("Marks given: 0 of 3."));
        });
        await AssertTheKeyIsNowhereAsync(settings, written, $"-{PlayedRuns.NobodyOutside}.json");
    }

    /// <summary>
    /// A stop key pressed while the Eye still starts, when the agent's own host isn't there to hear it, ends the
    /// program with the model never asked.
    /// </summary>
    [TestCase(Evals)]
    [TestCase(Typed)]
    public async Task AStopKeyWhileTheEyeStarts_IsHeard(string asked)
    {
        var keys = new ConcurrentQueue<string>();
        await using var model = await StartRefusingModelAsync(StatusCodes.Status401Unauthorized, keys);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, await AcceptedHashAsync()),
            ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));

        var written = await RunToItsEndAsync(settings, async program =>
        {
            await StopMoment.WaitUntilTheEyeListensAsync();
            await StopMoment.PressAsync(program);
        }, asked);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("You stopped it."));
            Assert.That(keys, Is.Empty);
        });
    }

    /// <summary>
    /// A model on this machine that refuses every request with this status, keeps the key each came with, and repeats
    /// it in its answer.
    /// </summary>
    private static async Task<WebApplication> StartRefusingModelAsync(int status, ConcurrentQueue<string> keys)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var model = builder.Build();
        model.MapFallback(request =>
        {
            var key = request.Request.Headers["x-api-key"].ToString();
            keys.Enqueue(key);
            request.Response.StatusCode = status;
            return request.Response.WriteAsync(
                $$$"""{"type":"error","error":{"type":"api_error","message":"refused, x-api-key: {{{key}}}"}}""");
        });
        await model.StartAsync();
        return model;
    }

    /// <summary>The hash a person accepted for the pretend Eye's tools, as it words them now.</summary>
    private static async Task<string> AcceptedHashAsync()
    {
        await using var eye = await PretendEye.StartAsync();
        return await PersonsSettings.HashOfAsync(eye);
    }

    /// <summary>
    /// The key is on no line the program wrote, and in none of the files it left, one of which ends in this.
    /// </summary>
    private static async Task AssertTheKeyIsNowhereAsync(PersonsSettings settings, string written,
        string left = ".log")
    {
        Assert.That(written, Does.Not.Contain(PersonsSettings.StandInKey));
        string[] files = Directory.Exists(settings.Logs)
            ? Directory.GetFiles(settings.Logs, "*", SearchOption.AllDirectories)
            : [];
        Assert.That(files, Has.Some.EndsWith(left), "What the run leaves.");
        foreach (var file in files)
            Assert.That(await File.ReadAllTextAsync(file), Does.Not.Contain(PersonsSettings.StandInKey), file);
    }

    /// <summary>
    /// The person's settings with the real provider, whose address nothing listens at, and these over it.
    /// </summary>
    private static PersonsSettings Kept(params (string Name, string Value)[] more)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Llm:Profiles:anthropic:Provider"] = "anthropic",
            ["Llm:Profiles:anthropic:Endpoint"] = $"http://127.0.0.1:{FreePort()}"
        };
        foreach (var (name, value) in more)
            settings[name] = value;
        return new PersonsSettings(settings);
    }

    /// <summary>
    /// Starts the program with these words after its name, in the settings' own folder, and gives back all it wrote. It
    /// fails when the program doesn't end, ends as a pass or a fail, or shows a stack trace.
    /// </summary>
    private static Task<string> RunToItsEndAsync(PersonsSettings settings, string asked) =>
        RunToItsEndAsync(settings, _ => Task.CompletedTask, asked);

    /// <summary>The same, doing this to the program while it runs.</summary>
    private static async Task<string> RunToItsEndAsync(PersonsSettings settings, Func<Process, Task> meanwhile,
        string asked)
    {
        // The child is started with this process's variables, which the settings already cleaned.
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = settings.Root
        };
        start.ArgumentList.Add(typeof(LiveBench).Assembly.Location);
        foreach (var word in asked.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            start.ArgumentList.Add(word);
        StopMoment.Prepare(start);

        using var program = BenchProgram.Start(start);
        var errors = program.StandardError.ReadToEndAsync();
        var output = program.StandardOutput.ReadToEndAsync();

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            await meanwhile(program);
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            Assert.Fail($"The program was still running after {Patience}.");
        }
        finally
        {
            // Nothing of it is left behind, however the test ended.
            if (!program.HasExited) program.Kill(entireProcessTree: true);
        }

        var written = $"{await output}{await errors}";
        Assert.That(program.ExitCode, Is.EqualTo(Unfinished), written);
        Assert.That(written, Does.Not.Contain("   at "), "a stack trace");
        return written;
    }

    /// <summary>A port on this machine that nothing listens on: one the system handed out and got back.</summary>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
