using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Looking;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Looking.Marking;
using Nagwag.Bench.Checks.Looking.Results;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Looking;

/// <summary>The model trial with a scripted model and made-up cases, so nothing is paid and no key is used.</summary>
[Category("Integration")]
[NonParallelizable]
public class LookRunTests
{
    private const string Story = "The man in the red hat lives here.";

    private const string Answer =
        """{"people":[{"like":"man1","seen":"whole","sure":true,"where":"left"}],"steps":[],"cannot_see":""}""";

    private const string Credit = "Your credit balance is too low to access the API.";

    private PersonsSettings _settings = null!;
    private string _folder = "";
    private readonly StringWriter _screen = new();

    /// <summary>A person who stands in, and a folder with one same case of two made-up photos.</summary>
    [SetUp]
    public void Make()
    {
        _settings = new PersonsSettings([]);
        _folder = Directory.CreateTempSubdirectory("looks-").FullName;
        _screen.GetStringBuilder().Clear();
        foreach (var name in new[] { "a.png", "b.png" })
            File.WriteAllBytes(Path.Combine(_folder, name), Picture());
        File.WriteAllText(Path.Combine(_folder, "cases.json"), $$"""
            {"cases":[{"id":"one","about":"a test","kind":"same","story":"{{Story}}","looks":"tall, dark coat",
              "photos":[{"file":"a.png","at":0.0},{"file":"b.png","at":2.0,"man1":true}]}]}
            """);
    }

    /// <summary>Takes it all away.</summary>
    [TearDown]
    public void Remove()
    {
        _settings.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>With room for one call at its dearest, one is made and the next, which could pass it, is not.</summary>
    [Test]
    public async Task TheStop_HoldsBeforeACallThatCouldPassIt()
    {
        var most = LookPrices.Load().Most(Calls()[0]);
        // The first answer costs about what the first call could, at Haiku's 0.50 dollars a million tokens out.
        var usage = ScriptedBench.Tokens(0, (int)(most / 0.50m * 1_000_000m));

        var verdict = await RunAsync(Scripted(usage, Answer, Answer), most * 1.5m);

        var kept = Kept();
        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.Not.EqualTo(EvalVerdict.Passed));
            Assert.That(kept.Calls, Has.Count.EqualTo(1));
            Assert.That(kept.Stopped, Does.Contain("could take the run past"));
        });
    }

    /// <summary>
    /// Every answer is on disk before the next call, a stop keeps them, and the story goes only with the runs that
    /// have it, as outside words.
    /// </summary>
    [Test]
    public async Task EachAnswer_IsKeptAsItComes_AndTheStoryOnlyWhereItBelongs()
    {
        using var stop = new CancellationTokenSource();
        var onDisk = -1;
        var model = new ScriptedModel
        {
            Usage = ScriptedBench.Tokens(1000, 100),
            Failure = () =>
            {
                onDisk = Kept().Calls.Count;
                stop.Cancel();
                return new OperationCanceledException();
            }
        };
        for (var at = 0; at < 4; at++)
            model.AddWords(Answer);

        await RunAsync(model, stopping: stop.Token);

        var kept = Kept();
        var sent = model.Requests.All.Select(request => string.Join('\n', request.Parts.Values)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(onDisk, Is.EqualTo(4));
            Assert.That(kept.Calls, Has.Count.EqualTo(4));
            Assert.That(kept.Calls[0].Answer, Is.EqualTo(Answer));
            Assert.That(kept.Stopped, Does.Contain("You stopped it."));
            // Three times with the story first, then without.
            Assert.That(sent.Take(3), Has.All.Contains(Story).And.All.Contains("outside"));
            Assert.That(sent.Skip(3), Has.None.Contains(Story));
        });
    }

    /// <summary>A failed call is failed and never wrong, and three in a row end the run.</summary>
    [Test]
    public async Task FailedCalls_AreNeverWrong_AndThreeInARowEndIt()
    {
        var model = new ScriptedModel
        {
            Usage = ScriptedBench.Tokens(1000, 100),
            Failure = () => new HttpRequestException("busy", null, System.Net.HttpStatusCode.ServiceUnavailable)
        };

        await RunAsync(model);

        var kept = Kept();
        Assert.Multiple(() =>
        {
            Assert.That(kept.Calls.Select(call => call.Mark), Is.EqualTo(Enumerable.Repeat(Mark.Failed, 3)));
            Assert.That(kept.Stopped, Does.Contain("3 calls in a row failed"));
        });
    }

    /// <summary>The credit used up ends the run at once, said plainly.</summary>
    [TestCase(400)]
    [TestCase(402)]
    public async Task CreditUsedUp_EndsTheRun_AndSaysSo(int status)
    {
        var model = new ScriptedModel
        {
            Failure = () => new HttpRequestException(Credit, null, (System.Net.HttpStatusCode)status)
        };

        await RunAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(Kept().Calls, Has.Count.EqualTo(1));
            Assert.That(_screen.ToString(), Does.Contain("your credit balance is too low"));
        });
    }

    /// <summary>The count says the calls and the most they cost, and asks nothing.</summary>
    [Test]
    public void TheCount_SaysCallsAndMost_AndNeedsNoModel()
    {
        LookCount.Tell(CaseFile.Read(_folder), LookPrices.Load(), _screen);

        Assert.Multiple(() =>
        {
            Assert.That(_screen.ToString(), Does.Contain("claude-opus-5-6: 6 calls, at most $"));
            Assert.That(_screen.ToString(), Does.Contain("In all 18 calls, at most $"));
            Assert.That(File.Exists(Path.Combine(_folder, "results.json")), Is.False);
        });
    }

    /// <summary>A PNG of one pixel.</summary>
    private static byte[] Picture() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private IReadOnlyList<PlannedCall> Calls() =>
        PlannedCall.All(CaseFile.Read(_folder), LookSettings.Models, LookSettings.Times);

    private static ScriptedModel Scripted(params string[] answers) =>
        Scripted(ScriptedBench.Tokens(1000, 100), answers);

    private static ScriptedModel Scripted(UsageDetails usage, params string[] answers)
    {
        var model = new ScriptedModel { Usage = usage };
        foreach (var answer in answers)
            model.AddWords(answer);
        return model;
    }

    private async Task<EvalVerdict> RunAsync(ScriptedModel model, decimal mostUsd = LookSettings.MostUsd,
        CancellationToken stopping = default)
    {
        using var settings = EvalsSettings.CreateBuilder().Configuration;
        using var looker = new LiveLooker(settings, LookPrices.Load(), new ScriptedProvider(model));
        return await new LookRun(looker, _screen, mostUsd).RunAsync(CaseFile.Read(_folder), _folder, stopping);
    }

    private LookResults Kept() =>
        StrictJson.Read<LookResults>(File.ReadAllText(Path.Combine(_folder, "results.json")));
}
