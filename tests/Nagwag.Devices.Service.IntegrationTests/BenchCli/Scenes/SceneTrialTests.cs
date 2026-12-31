using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Kept;
using Nagwag.Bench.Checks.Scenes.Stops;
using Nagwag.Bench.Testing.Model;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Scenes;

/// <summary>The trial of the written scenes, with a pretend model: it goes on where it stopped.</summary>
[Category("Integration")]
public sealed class SceneTrialTests
{
    private string _path = "";
    private int _asked;

    /// <summary>A file of its own for each test.</summary>
    [SetUp]
    public void ChooseAFile() => (_path, _asked) =
        (Path.Combine(Directory.CreateTempSubdirectory("nagwag-scenes-").FullName, "trial.jsonl"), 0);

    /// <summary>Takes it away.</summary>
    [TearDown]
    public void DeleteIt() => Directory.Delete(Path.GetDirectoryName(_path)!, recursive: true);

    /// <summary>
    /// All 288 questions with a failure on the way. The second start asks only what is open, the failed request stays
    /// counted, and good answers count as right in every form.
    /// </summary>
    [Test]
    public async Task ATrialThatBrokeOff_GoesOnWhereItStopped()
    {
        using var screen = new StringWriter();

        var first = await RunAsync(new TrialPrice(0.1m, 0.5m), screen, failsAt: 100);
        var second = await RunAsync(new TrialPrice(0.1m, 0.5m), screen);

        var kept = new TrialFile(_path);
        Assert.Multiple(() =>
        {
            Assert.That((first, second), Is.EqualTo((EvalVerdict.Unfinished, EvalVerdict.Passed)));
            Assert.That(kept.Answers, Has.Count.EqualTo(288));
            Assert.That((kept.Requests, _asked), Is.EqualTo((289, 289)));
            Assert.That(kept.SpentUsd, Is.GreaterThan(288 * 0.00012m).And.LessThan(0.05m));
            foreach (var form in (string[])["text", "json", "svg", "all"])
                Assert.That(screen.ToString(), Does.Contain($"{form}: 72 answers, 24 of the 24 scenes right"));
        });
    }

    /// <summary>The next request goes only when it fits under the money at the most it can cost.</summary>
    [Test]
    public async Task TheMoney_IsNeverPassed()
    {
        var ended = await RunAsync(new TrialPrice(40m, 0m), TextWriter.Null, tellsTokens: false);

        var spent = new TrialFile(_path).SpentUsd;
        Assert.That(ended, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(spent, Is.GreaterThan(0.5m).And.LessThanOrEqualTo(TrialStops.MostUsd));
        Assert.That(_asked, Is.EqualTo(new TrialFile(_path).Requests).And.LessThan(5));
    }

    /// <summary>Requests of earlier starts count, also those that were never answered.</summary>
    [Test]
    public async Task TheThreeHundredthRequest_IsTheLast()
    {
        var kept = new TrialFile(_path);
        for (var sent = 0; sent < TrialStops.MostRequests - 1; sent++) kept.Add(new TrialLine("cat", 0, null));

        var ended = await RunAsync(new TrialPrice(0.1m, 0.5m), TextWriter.Null);

        Assert.That((ended, _asked), Is.EqualTo((EvalVerdict.Unfinished, 1)));
    }

    /// <summary>Anything of a picture stops a request: a file, an address or its bytes in words.</summary>
    [Test]
    public void APicture_IsRefused()
    {
        AIContent[] pictures =
        [
            new DataContent(new byte[] { 1, 2 }, "image/jpeg"), new TextContent("data:image/png;base64,AAAA"),
            new TextContent("<svg><image href='x'/></svg>"), new TextContent("nagwag://photos/1"),
            new TextContent("gate.jpg"), new TextContent(Convert.ToBase64String(new byte[300]))
        ];

        foreach (var picture in pictures)
            Assert.That(() => PictureGuard.Check([new ChatMessage(ChatRole.User, [picture])]),
                Throws.InvalidOperationException);
        Assert.That(() => PictureGuard.Check(SceneRequest.Write(SceneAsk.Every[3])), Throws.Nothing);
    }

    /// <summary>The instructions speak of the scene and of ids, and no more of looking or of names.</summary>
    [Test]
    public void TheInstructions_SpeakOfTheSceneAlone()
    {
        var said = SceneRequest.Write(SceneAsk.Every[0])[0].Text;

        Assert.That(said, Does.Contain("## The scene").And.Contain("3. End your turn with `Conclude`")
            .And.Contain("P1 sits at the desk").And.Not.Contain("LookNow").And.Not.Contain("LookCloser")
            .And.Not.Contain("an 1"));
    }

    private async Task<EvalVerdict> RunAsync(TrialPrice price, TextWriter screen, int failsAt = 0,
        bool tellsTokens = true)
    {
        using var model = new ScriptedModel
        {
            Usage = tellsTokens ? new UsageDetails { InputTokenCount = 1000, OutputTokenCount = 50 } : null,
            Standing = (messages, _, _) => ++_asked == failsAt
                ? throw new HttpRequestException()
                : Task.FromResult<AIContent>(Conclude(messages[^1].Text))
        };
        return await new SceneTrial(model, SceneModel.Gemma, price, new TrialFile(_path), screen).RunAsync();
    }

    /// <summary>A good watchman's end of the turn: nothing for no news, and else a doubt that is always true.</summary>
    private static FunctionCallContent Conclude(string scene)
    {
        var isNews = !scene.Contains("NEW: nothing") && !scene.Contains("\"new\":\"nothing\"");
        return new FunctionCallContent("", "Conclude", new Dictionary<string, object?>
        {
            ["finding"] = isNews ? "SomethingNew" : "NothingNew",
            ["answer"] = isNews ? "There may be somebody there." : ""
        });
    }
}
